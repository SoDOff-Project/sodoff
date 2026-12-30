using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using sodoff.Attributes;
using sodoff.Configuration;
using sodoff.Model;
using sodoff.Schema;
using sodoff.Services;
using sodoff.Util;

namespace sodoff.Controllers.Common;

public class MMOController : Controller {

    private readonly DBContext ctx;
    private readonly MMOConfigService mmoConfigService;
    private readonly IOptions<ApiServerConfig> config;

    public MMOController(DBContext ctx, MMOConfigService mmoConfigService, IOptions<ApiServerConfig> config) {
        this.ctx = ctx;
        this.mmoConfigService = mmoConfigService;
        this.config = config;
    }

    // called by sodoff-mmo when player enters or leaves a room, no room means player can't be visited now
    [HttpPost]
    [Route("MMO/SetLocation")]
    public async Task<IActionResult> SetLocation([FromForm] Guid token, [FromForm] int clientId, [FromForm] string? zone, [FromForm] int? roomId) {
        int? vikingId = await ctx.Sessions.Where(s => s.ApiToken == token).Select(s => s.VikingId).FirstOrDefaultAsync();
        if (vikingId is null)
            return Unauthorized();

        if (roomId != null && !string.IsNullOrEmpty(zone))
            PlayerLocations.Set(vikingId.Value, new PlayerLocations.Location(clientId, zone, roomId.Value));
        else
            PlayerLocations.Remove(vikingId.Value, clientId);
        return Ok();
    }

    public record PlayerEvent(Guid Token, string[] Data);

    // called by sodoff-mmo with tokens of connected players
    [HttpPost]
    [Produces("application/json")]
    [Route("MMO/GetEvents")]
    public async Task<IActionResult> GetEvents([FromForm] List<Guid> token) {
        // this is called every 2 seconds, so avoid the database query when there is nothing to send
        if (!MMOEvents.Any())
            return Ok(new List<PlayerEvent>());

        var sessions = await ctx.Sessions.Where(s => token.Contains(s.ApiToken) && s.VikingId != null)
            .Select(s => new { s.ApiToken, VikingId = s.VikingId!.Value }).ToListAsync();
        // events are removed from the list here, so each one is sent only once
        ILookup<int, string[]> events = MMOEvents.Take(sessions.Select(s => s.VikingId).ToHashSet());
        return Ok(sessions.SelectMany(s => events[s.VikingId].Select(data => new PlayerEvent(s.ApiToken, data))).ToList());
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("ContentWebService.asmx/GetBuddyLocation")] // used for all visits, not only for buddies
    [VikingSession]
    public async Task<BuddyLocation?> GetBuddyLocation(Viking viking, [FromForm] Guid buddyUserID, [FromForm] string apiKey) {
        // players are visited from clan member lists (also of other clans), so only members of clans can be visited
        int? targetId = await ctx.GroupMembers.Where(m => m.Viking.Uid == buddyUserID).Select(m => (int?)m.VikingID).FirstOrDefaultAsync();
        PlayerLocations.Location? location = targetId is null ? null : PlayerLocations.Get(targetId.Value);
        if (location is null)
            return null; // client shows "can't be visited" message

        // Must be exactly the address the client is already using, otherwise it reconnects to the one from here.
        // Clients not listed in mmo.xml (e.g. SoD 3.31) use MMOServer from DWADragonsMain.xml, so MMOAdress must be the same.
        MMOServerData? server = mmoConfigService.GetMMOServerInformation(ClientVersion.GetVersion(apiKey))
            .MMOServerDataArray?.FirstOrDefault(s => s.ZoneName == location.Zone);

        return new BuddyLocation {
            UserID = buddyUserID.ToString(),
            Server = server?.IPAddress ?? config.Value.MMOAdress,
            Zone = location.Zone,
            Room = location.RoomId.ToString(),
            MultiplayerID = location.ClientId,
            ServerVersion = server?.Version ?? "S2X"
        };
    }
}
