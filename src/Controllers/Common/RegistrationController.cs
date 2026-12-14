using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using sodoff.Attributes;
using sodoff.Model;
using sodoff.Schema;
using sodoff.Services;
using sodoff.Util;

namespace sodoff.Controllers.Common;

public class RegistrationController : Controller {

    // guest accounts are normal users with this username prefix
    private const string GuestUsernamePrefix = "guest-";

    private readonly DBContext ctx;
    private ItemService itemService;
    private MissionService missionService;
    private RoomService roomService;
    private KeyValueService keyValueService;

    public RegistrationController(DBContext ctx, ItemService itemService, MissionService missionService, RoomService roomService, KeyValueService keyValueService) {
        this.ctx = ctx;
        this.itemService = itemService;
        this.missionService = missionService;
        this.roomService = roomService;
        this.keyValueService = keyValueService;
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("v3/RegistrationWebService.asmx/DeleteProfile")]
    public IActionResult DeleteProfile([FromForm] Guid apiToken, [FromForm] Guid userID) {
        User? user = ctx.Sessions.FirstOrDefault(e => e.ApiToken == apiToken)?.User;
        if (user is null) {
            return Ok(DeleteProfileStatus.OWNER_ID_NOT_FOUND);
        }

        Viking? viking = ctx.Vikings.FirstOrDefault(e => e.Uid == userID);
        if (viking is null) {
            return Ok(DeleteProfileStatus.PROFILE_NOT_FOUND);
        }

        if (user != viking.User) {
            return Ok(DeleteProfileStatus.PROFILE_NOT_OWNED_BY_THIS_OWNER);
        }

        ctx.Vikings.Remove(viking);
        ctx.SaveChanges();

        return Ok(DeleteProfileStatus.SUCCESS);
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("v3/RegistrationWebService.asmx/RegisterParent")]
    [DecryptRequest("parentRegistrationData")]
    [EncryptResponse]
    public IActionResult RegisterParent([FromForm] string apiKey) {
        ParentRegistrationData data = XmlUtil.DeserializeXml<ParentRegistrationData>(Request.Form["parentRegistrationData"]);
        User u = new User {
            Id = Guid.NewGuid(),
            Username = data.ChildList[0].ChildName,
            Password = new PasswordHasher<object>().HashPassword(null, data.Password),
            Email = data.Email
        };

        // Check if user exists
        uint gameVersion = ClientVersion.GetVersion(apiKey);
        if (gameVersion <= ClientVersion.Max_OldJS) {
            if (ctx.Users.Count(e => e.Email == u.Email) > 0) {
                return Ok(new RegistrationResult { Status = MembershipUserStatus.DuplicateEmail });
            }
        }
        if (ctx.Users.Count(e => e.Username== u.Username) > 0 || u.Username.StartsWith(GuestUsernamePrefix)) {
            return Ok(new RegistrationResult { Status = MembershipUserStatus.DuplicateUserName });
        }

        ctx.Users.Add(u);
        ctx.SaveChanges();

        // registration from guest account, move guest vikings to new account
        ChildRegistrationData? guestData = data.ChildList.FirstOrDefault(e => e.IsGuest == true);
        if (guestData != null && !String.IsNullOrEmpty(guestData.GuestUserName)) {
            string guestUsername = GetGuestUsername(guestData.GuestUserName);
            User? guest = ctx.Users.FirstOrDefault(e => e.Username == guestUsername);
            if (guest != null) {
                foreach (Viking viking in guest.Vikings.ToList()) {
                    viking.User = u;
                }
                ctx.Users.Remove(guest);
                ctx.SaveChanges();
            }
        }

        if (gameVersion <= ClientVersion.Max_OldJS) {
            CreateViking(u, data.ChildList[0], gameVersion);
        }

        ParentLoginInfo pli = new ParentLoginInfo {
            UserName = u.Username,
            ApiToken = Guid.NewGuid().ToString(),
            UserID = u.Id.ToString(),
            Status = MembershipUserStatus.Success,
            UnAuthorized = false
        };

        var response = new RegistrationResult {
            ParentLoginInfo = pli,
            UserID = u.Id.ToString(),
            Status = MembershipUserStatus.Success,
            ApiToken = Guid.NewGuid().ToString()
        };

        return Ok(response);
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("v3/AuthenticationWebService.asmx/LoginGuest")]
    [DecryptRequest("guestLoginData")]
    [EncryptResponse]
    public IActionResult LoginGuest([FromForm] string apiKey) {
        GuestLoginData data = XmlUtil.DeserializeXml<GuestLoginData>(Request.Form["guestLoginData"]);
        if (String.IsNullOrEmpty(data.UserName)) {
            return Ok(new ParentLoginInfo { Status = MembershipUserStatus.InvalidGuestChildUserName });
        }

        string username = GetGuestUsername(data.UserName);
        User? user = ctx.Users.FirstOrDefault(e => e.Username == username);
        if (user is null) {
            user = new User {
                Id = Guid.NewGuid(),
                Username = username,
                Email = "",
                // random password, guest can't login by password
                Password = new PasswordHasher<object>().HashPassword(null, Guid.NewGuid().ToString())
            };
            ctx.Users.Add(user);
            ctx.SaveChanges();
        }

        // client expects guest to always have viking
        Viking? viking = ctx.Vikings.FirstOrDefault(e => e.UserId == user.Id);
        if (viking is null) {
            string name;
            do {
                name = "Guest" + Random.Shared.Next(10000, 100000);
            } while (ctx.Vikings.Count(e => e.Name == name) > 0);

            viking = CreateViking(user, new ChildRegistrationData { ChildName = name }, ClientVersion.GetVersion(apiKey));
        }

        // client uses this token directly as viking token (and also as parent token)
        Session session = new Session {
            Viking = viking,
            ApiToken = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };
        ctx.Sessions.Add(session);
        ctx.SaveChanges();

        return Ok(new ParentLoginInfo {
            UserName = viking.Name,
            ApiToken = session.ApiToken.ToString(),
            UserID = user.Id.ToString(),
            Status = MembershipUserStatus.Success,
            SendActivationReminder = false,
            UnAuthorized = false,
            ChildList = new sodoff.Schema.UserLoginInfo[] {
                new sodoff.Schema.UserLoginInfo { UserName = viking.Name, UserID = viking.Uid.ToString() }
            }
        });
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("V4/RegistrationWebService.asmx/RegisterChild")]
    [DecryptRequest("childRegistrationData")]
    [EncryptResponse]
    public IActionResult RegisterChild([FromForm] Guid parentApiToken, [FromForm] string apiKey) {
        User? user = ctx.Sessions.FirstOrDefault(e => e.ApiToken == parentApiToken)?.User;
        if (user is null) {
            return Ok(new RegistrationResult{
                Status = MembershipUserStatus.InvalidApiToken
            });
        }

        // Check if name populated
        ChildRegistrationData data = XmlUtil.DeserializeXml<ChildRegistrationData>(Request.Form["childRegistrationData"]);
        if (String.IsNullOrWhiteSpace(data.ChildName)) {
            return Ok(new RegistrationResult { Status = MembershipUserStatus.ValidationError });
        }

        // Check if viking exists
        if (ctx.Vikings.Count(e => e.Name == data.ChildName) > 0) {
            return Ok(new RegistrationResult { Status = MembershipUserStatus.DuplicateUserName });
        }

        Viking v = CreateViking(user, data, ClientVersion.GetVersion(apiKey));

        return Ok(new RegistrationResult {
            UserID = v.Uid.ToString(),
            Status = MembershipUserStatus.Success
        });
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("V3/RegistrationWebService.asmx/RegisterChild")] // used by SoD 1.13 and Magic & Mythies
    [DecryptRequest("childRegistrationData")]
    public IActionResult RegisterChildV3([FromForm] Guid parentApiToken, [FromForm] string apiKey) {
        User? user = ctx.Sessions.FirstOrDefault(e => e.ApiToken == parentApiToken)?.User;
        if (user is null) {
            return Ok(new RegistrationResult{
                Status = MembershipUserStatus.InvalidApiToken
            });
        }

        // Check if name populated
        ChildRegistrationData data = XmlUtil.DeserializeXml<ChildRegistrationData>(Request.Form["childRegistrationData"]);
        if (String.IsNullOrWhiteSpace(data.ChildName)) {
            return Ok(MembershipUserStatus.ValidationError);
        }

        // Check if viking exists
        if (ctx.Vikings.Count(e => e.Name == data.ChildName) > 0) {
            return Ok(MembershipUserStatus.DuplicateUserName);
        }

        Viking v = CreateViking(user, data, ClientVersion.GetVersion(apiKey));

        return Ok(MembershipUserStatus.Success);
    }

    private string GetGuestUsername(string guestUserName) {
        // client sends device id as guest user name, so don't store it directly
        return GuestUsernamePrefix + Md5.GetMd5Hash(guestUserName);
    }

    private Viking CreateViking(User user, ChildRegistrationData data, uint gameVersion) {
        List<InventoryItem> items = new();
        if (gameVersion >= ClientVersion.Min_SoD) {
            items.Add( new InventoryItem { ItemId = 8977, Quantity = 1 } ); // DragonStableINTDO - Dragons Dragon Stable
        }

        Viking v = new Viking {
            Uid = Guid.NewGuid(),
            Name = data.ChildName,
            User = user,
            InventoryItems = items,
            AchievementPoints = new List<AchievementPoints>(),
            Rooms = new List<Room>(),
            CreationDate = DateTime.UtcNow,
            BirthDate = data.BirthDate
        };

        missionService.SetUpMissions(v, gameVersion);

        if (data.Gender == "Boy") v.Gender = Gender.Male;
        else if (data.Gender == "Girl") v.Gender = Gender.Female;

        ctx.Vikings.Add(v);
        ctx.SaveChanges();

        if (gameVersion >= ClientVersion.MaM && gameVersion < 0xa2a09a0a) {
            keyValueService.SetPairData(null, v, null, 2017, new Schema.PairData {
                Pairs = new Schema.Pair[]{
                    new Schema.Pair {
                        // avoid show change viking name dialog
                        PairKey = "AvatarNameCustomizationDone",
                        PairValue = "1"
                    },
                }
            });
        }

        roomService.CreateRoom(v, "MyRoomINT");

        return v;
    }
}
