using System.Globalization;
using sodoff.Model;
using sodoff.Schema;

namespace sodoff.Services;

public class BuddyService {
    // message type used by client for buddy requests
    public const int BuddyRequestMessageType = 5;

    // only to not show ids directly
    private const int FriendCodeMask = 0x5D0FF;

    private readonly DBContext ctx;

    public BuddyService(DBContext ctx) {
        this.ctx = ctx;
    }

    public Schema.Buddy[] GetBuddyList(Viking viking) {
        return viking.Buddies.Select(b => new Schema.Buddy {
            UserID = b.BuddyViking.Uid.ToString(),
            DisplayName = b.BuddyViking.Name,
            Status = b.Status,
            CreateDate = b.CreateDate,
            Online = false, // TODO: needs info from mmo server
            OnMobile = false,
            BestBuddy = b.BestBuddy
        }).ToArray();
    }

    public int GetBuddyCount(Viking viking) {
        return viking.Buddies.Count(b => b.Status == BuddyStatus.Approved);
    }

    public BuddyActionResult AddBuddy(Viking viking, Viking? other) {
        if (other is null)
            return new BuddyActionResult { Result = BuddyActionResultType.Unknown };
        if (other == viking)
            return new BuddyActionResult { Result = BuddyActionResultType.CannotAddSelf };

        Model.Buddy? mine = GetRelation(viking, other);
        Model.Buddy? theirs = GetRelation(other, viking);

        if (mine != null && mine.Status >= BuddyStatus.BlockedByOther)
            return new BuddyActionResult { Result = BuddyActionResultType.Unknown, Status = mine.Status, BuddyUserID = other.Uid.ToString() };
        if (mine != null && mine.Status != BuddyStatus.PendingApprovalFromSelf)
            return new BuddyActionResult { Result = BuddyActionResultType.AlreadyInList, Status = mine.Status, BuddyUserID = other.Uid.ToString() };

        if (mine != null) {
            // other viking already asked us, so just approve
            mine.Status = BuddyStatus.Approved;
            theirs.Status = BuddyStatus.Approved;
            RemoveBuddyRequests(viking, other);
        } else {
            mine = CreateRelation(viking, other, BuddyStatus.PendingApprovalFromOther);
            theirs = CreateRelation(other, viking, BuddyStatus.PendingApprovalFromSelf);
            ctx.UserMessages.Add(new UserMessage {
                Viking = other,
                FromViking = viking,
                MessageTypeId = BuddyRequestMessageType,
                MemberMessage = "[[Line1]]=[[{{BuddyUserName}} wants to be your friend!]]",
                CreateDate = DateTime.UtcNow
            });
        }
        ctx.SaveChanges();

        return new BuddyActionResult {
            Result = BuddyActionResultType.Success,
            Status = mine.Status,
            BuddyUserID = other.Uid.ToString()
        };
    }

    public bool ApproveBuddy(Viking viking, Viking? other) {
        if (other is null)
            return false;

        Model.Buddy? mine = GetRelation(viking, other);
        Model.Buddy? theirs = GetRelation(other, viking);
        if (mine is null || theirs is null || mine.Status != BuddyStatus.PendingApprovalFromSelf)
            return false;

        mine.Status = BuddyStatus.Approved;
        theirs.Status = BuddyStatus.Approved;
        RemoveBuddyRequests(viking, other);
        ctx.SaveChanges();
        return true;
    }

    public bool RemoveBuddy(Viking viking, Viking? other) {
        if (other is null)
            return false;

        Model.Buddy? mine = GetRelation(viking, other);
        Model.Buddy? theirs = GetRelation(other, viking);
        if (mine is null)
            return false;

        if (mine.Status == BuddyStatus.BlockedByOther)
            return false;

        if (mine.Status == BuddyStatus.BlockedByBoth) {
            // unblock, but keep block from other side
            mine.Status = BuddyStatus.BlockedByOther;
            theirs.Status = BuddyStatus.BlockedBySelf;
        } else {
            ctx.Buddies.Remove(mine);
            if (theirs != null)
                ctx.Buddies.Remove(theirs);
        }
        RemoveBuddyRequests(viking, other);
        RemoveBuddyRequests(other, viking);
        ctx.SaveChanges();
        return true;
    }

    public bool BlockBuddy(Viking viking, Viking? other) {
        if (other is null || other == viking)
            return false;

        Model.Buddy? mine = GetRelation(viking, other);
        Model.Buddy? theirs = GetRelation(other, viking);
        mine ??= CreateRelation(viking, other, BuddyStatus.Unknown);
        theirs ??= CreateRelation(other, viking, BuddyStatus.Unknown);

        if (mine.Status == BuddyStatus.BlockedByOther || mine.Status == BuddyStatus.BlockedByBoth) {
            mine.Status = BuddyStatus.BlockedByBoth;
            theirs.Status = BuddyStatus.BlockedByBoth;
        } else {
            mine.Status = BuddyStatus.BlockedBySelf;
            theirs.Status = BuddyStatus.BlockedByOther;
        }
        mine.BestBuddy = false;
        theirs.BestBuddy = false;
        RemoveBuddyRequests(viking, other);
        RemoveBuddyRequests(other, viking);
        ctx.SaveChanges();
        return true;
    }

    public bool UpdateBestBuddy(Viking viking, Viking? other, bool bestBuddy) {
        if (other is null)
            return false;

        Model.Buddy? mine = GetRelation(viking, other);
        if (mine is null || mine.Status != BuddyStatus.Approved)
            return false;

        mine.BestBuddy = bestBuddy;
        ctx.SaveChanges();
        return true;
    }

    public string GetFriendCode(Viking viking) {
        // reversible, so no need to store it
        return (viking.Id ^ FriendCodeMask).ToString("X8");
    }

    public Viking? GetVikingByFriendCode(string code) {
        if (!int.TryParse(code.Trim(), NumberStyles.HexNumber, null, out int id))
            return null;
        id ^= FriendCodeMask;
        return ctx.Vikings.FirstOrDefault(v => v.Id == id);
    }

    private Model.Buddy? GetRelation(Viking viking, Viking other) {
        return viking.Buddies.FirstOrDefault(b => b.BuddyVikingId == other.Id);
    }

    private Model.Buddy CreateRelation(Viking viking, Viking other, BuddyStatus status) {
        Model.Buddy buddy = new Model.Buddy {
            Viking = viking,
            BuddyViking = other,
            Status = status,
            CreateDate = DateTime.UtcNow
        };
        viking.Buddies.Add(buddy);
        return buddy;
    }

    private void RemoveBuddyRequests(Viking viking, Viking from) {
        foreach (UserMessage message in viking.UserMessages.Where(m => m.FromVikingId == from.Id && m.MessageTypeId == BuddyRequestMessageType).ToList()) {
            ctx.UserMessages.Remove(message);
        }
    }
}
