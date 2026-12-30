using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sodoff.Attributes;
using sodoff.Model;
using sodoff.Schema;

namespace sodoff.Controllers.Common;
public class MessagingController : Controller {

    // message type used by client for clan invites
    private const int ClanInviteMessageType = 27;

    private readonly DBContext ctx;

    public MessagingController(DBContext ctx) {
        this.ctx = ctx;
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("MessagingWebService.asmx/GetUserMessageQueue")]
    [VikingSession]
    public async Task<ArrayOfMessageInfo?> GetUserMessageQueue(Viking viking, [FromForm] bool showDeletedMessages) {
        // TODO: only clan invites are implemented
        // NOTE: client forgets invites on each queue update, so send them until they are answered (ignore showOldMessages)
        var invites = await ctx.GroupInvites.Where(i => i.VikingId == viking.Id && (showDeletedMessages || !i.IsDeleted))
            .OrderByDescending(i => i.CreateDate)
            .Select(i => new { i.Id, i.Group.GroupID, FromUid = i.FromViking.Uid, FromName = i.FromViking.Name })
            .ToListAsync();
        if (invites.Count == 0)
            return null;

        return new ArrayOfMessageInfo {
            MessageInfo = invites.Select(i => {
                // Client selects text by role of invited viking in his current clan.
                // It replaces {{clanname}} and also loads data of the clan because of it, without this the invite is shown as not valid.
                string text = $"{i.FromName} invites you to join the clan {{{{clanname}}}}!";
                string message = string.Join("&&", new[] { "Line1", "None", "Member", "Elder", "Leader" }.Select(key => $"[[{key}]]=[[{text}]]"));
                return new MessageInfo {
                    UserMessageQueueID = i.Id,
                    MessageID = i.Id,
                    FromUserID = i.FromUid.ToString(),
                    MessageTypeID = ClanInviteMessageType,
                    MemberMessage = message,
                    NonMemberMessage = message,
                    Data = $"[[GroupID]]=[[{i.GroupID}]]"
                };
            }).ToArray()
        };
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("MessagingWebService.asmx/SendMessage")]
    public IActionResult SendMessage() {
        // TODO: this is a placeholder
        return Ok(false);
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("MessagingWebService.asmx/SaveMessage")]
    [VikingSession]
    public async Task<IActionResult> SaveMessage(Viking viking, [FromForm] int userMessageQueueID, [FromForm] bool isDeleted) {
        // TODO: only clan invites are implemented
        // check also VikingId, to not allow changing invites of other players
        GroupInvite? invite = await ctx.GroupInvites.FirstOrDefaultAsync(i => i.Id == userMessageQueueID && i.VikingId == viking.Id);
        if (invite is null)
            return Ok(false);

        invite.IsDeleted = isDeleted;
        await ctx.SaveChangesAsync();
        return Ok(true);
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("MessageWebService.asmx/GetCombinedListMessage")]
    public IActionResult GetCombinedListMessage()
    {
        // TODO - placeholder
        return Ok(new ArrayOfMessageInfo());
    }
}
