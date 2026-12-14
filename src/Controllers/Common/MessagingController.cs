using Microsoft.AspNetCore.Mvc;
using sodoff.Attributes;
using sodoff.Model;
using sodoff.Schema;
using sodoff.Util;

namespace sodoff.Controllers.Common;
public class MessagingController : Controller {

    // CombinedMessageType from client
    private const int CombinedMessageBoard = 2;
    private const int CombinedUserMessageQueue = 3;

    private readonly DBContext ctx;

    public MessagingController(DBContext ctx) {
        this.ctx = ctx;
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("MessagingWebService.asmx/GetUserMessageQueue")]
    [VikingSession]
    public ArrayOfMessageInfo? GetUserMessageQueue(Viking viking, [FromForm] bool showOldMessages, [FromForm] bool showDeletedMessages) {
        return new ArrayOfMessageInfo {
            MessageInfo = viking.UserMessages
                .Where(m => (showOldMessages || m.IsNew) && (showDeletedMessages || !m.IsDeleted))
                .OrderByDescending(m => m.CreateDate)
                .Select(ToMessageInfo)
                .ToArray()
        };
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("MessagingWebService.asmx/SendMessage")]
    public IActionResult SendMessage() {
        // TODO: this is a placeholder
        //       messageID refers to message templates from server side, we don't have them
        return Ok(false);
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("MessagingWebService.asmx/SaveMessage")]
    [VikingSession]
    public IActionResult SaveMessage(Viking viking, [FromForm] int userMessageQueueID, [FromForm] bool isNew, [FromForm] bool isDeleted) {
        UserMessage? message = viking.UserMessages.FirstOrDefault(m => m.Id == userMessageQueueID);
        if (message is null)
            return Ok(false);

        message.IsNew = isNew;
        message.IsDeleted = isDeleted;
        ctx.SaveChanges();
        return Ok(true);
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("MessageWebService.asmx/GetCombinedListMessage")]
    [VikingSession]
    public IActionResult GetCombinedListMessage(Viking viking, [FromForm] Guid userId) {
        Viking? owner = ctx.Vikings.FirstOrDefault(e => e.Uid == userId);
        if (owner is null)
            return Ok(new ArrayOfCombinedListMessage { CombinedListMessage = new CombinedListMessage[0] });

        List<CombinedListMessage> messages = new();

        foreach (Model.Message message in owner.MessageBoard) {
            // private messages are visible only for board owner and author
            if (message.IsPrivate && viking != owner && message.FromViking != viking)
                continue;
            messages.Add(new CombinedListMessage {
                MessageType = CombinedMessageBoard,
                MessageDate = message.CreateDate,
                MessageBody = XmlUtil.SerializeXml(ToSchemaMessage(message))
            });
        }

        if (owner == viking) {
            foreach (UserMessage message in viking.UserMessages.Where(m => !m.IsDeleted)) {
                messages.Add(new CombinedListMessage {
                    MessageType = CombinedUserMessageQueue,
                    MessageDate = message.CreateDate,
                    MessageBody = XmlUtil.SerializeXml(ToMessageInfo(message))
                });
            }
        }

        return Ok(new ArrayOfCombinedListMessage {
            CombinedListMessage = messages.OrderByDescending(m => m.MessageDate).ToArray()
        });
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("MessageWebService.asmx/RemoveMessageFromBoard")]
    [VikingSession]
    public IActionResult RemoveMessageFromBoard(Viking viking, [FromForm] int messageID) {
        Model.Message? message = ctx.Messages.FirstOrDefault(m => m.Id == messageID);
        if (message is null || (message.Viking != viking && message.FromViking != viking))
            return Ok(false);

        // removing first message of conversation removes whole conversation
        if (message.ReplyToMessageId is null)
            ctx.Messages.RemoveRange(ctx.Messages.Where(m => m.ConversationId == message.ConversationId));
        else
            ctx.Messages.Remove(message);
        ctx.SaveChanges();
        return Ok(true);
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("v3/MessageWebService.asmx/PostNewMessageToBoardWithRMF")]
    [VikingSession(UseLock = true)]
    public IActionResult PostNewMessageToBoard(Viking viking, [FromForm] string messagerequest) {
        return Ok(PostMessage(viking, XmlUtil.DeserializeXml<MessageRequest>(messagerequest)));
    }

    [HttpPost]
    [Produces("application/xml")]
    [Route("v3/MessageWebService.asmx/PostMessageReplyWithRMF")]
    [VikingSession(UseLock = true)]
    public IActionResult PostMessageReply(Viking viking, [FromForm] string messagerequest) {
        return Ok(PostMessage(viking, XmlUtil.DeserializeXml<MessageRequest>(messagerequest)));
    }

    private RMFMessageBoardPostResult PostMessage(Viking viking, MessageRequest request) {
        if (string.IsNullOrWhiteSpace(request.content))
            return new RMFMessageBoardPostResult { resultStatus = MessageResultStatus.FAILED };

        Viking? owner = null;
        Model.Message? replyToMessage = null;
        if (request.replyTo != null) {
            replyToMessage = ctx.Messages.FirstOrDefault(m => m.Id == request.replyTo);
            owner = replyToMessage?.Viking;
        } else if (Guid.TryParse(request.targetUser, out Guid targetUser)) {
            owner = ctx.Vikings.FirstOrDefault(e => e.Uid == targetUser);
        }
        if (owner is null)
            return new RMFMessageBoardPostResult { resultStatus = MessageResultStatus.FAILED };

        // do not allow posting on board of viking who blocked us
        BuddyStatus? status = owner.Buddies.FirstOrDefault(b => b.BuddyVikingId == viking.Id)?.Status;
        if (status == BuddyStatus.BlockedBySelf || status == BuddyStatus.BlockedByBoth)
            return new RMFMessageBoardPostResult { resultStatus = MessageResultStatus.FAILED };

        Model.Message message = new Model.Message {
            Viking = owner,
            FromViking = viking,
            ReplyToMessageId = replyToMessage?.Id,
            Content = request.content,
            Level = (int)request.level,
            DisplayAttribute = request.displayAttribute,
            IsPrivate = replyToMessage?.IsPrivate ?? request.isPrivate,
            CreateDate = DateTime.UtcNow
        };
        ctx.Messages.Add(message);
        ctx.SaveChanges();

        // new conversation starts with first message id
        message.ConversationId = replyToMessage?.ConversationId ?? message.Id;
        ctx.SaveChanges();

        return new RMFMessageBoardPostResult {
            resultStatus = MessageResultStatus.PASSED,
            MessageID = message.Id,
            CreateTime = message.CreateDate,
            originalMessage = message.Content,
            filteredMessage = message.Content
        };
    }

    private static MessageInfo ToMessageInfo(UserMessage message) {
        return new MessageInfo {
            UserMessageQueueID = message.Id,
            MessageID = message.Id,
            FromUserID = message.FromViking?.Uid.ToString(),
            MessageTypeID = message.MessageTypeId,
            MemberMessage = message.MemberMessage,
            NonMemberMessage = message.MemberMessage,
            Data = message.Data
        };
    }

    private static Schema.Message ToSchemaMessage(Model.Message message) {
        return new Schema.Message {
            MessageID = message.Id,
            Creator = message.FromViking.Uid.ToString(),
            MessageLevel = (MessageLevel)message.Level,
            MessageType = MessageType.Post,
            Content = message.Content,
            ReplyToMessageID = message.ReplyToMessageId,
            CreateTime = message.CreateDate,
            ConversationID = message.ConversationId,
            DisplayAttribute = message.DisplayAttribute,
            isPrivate = message.IsPrivate
        };
    }
}
