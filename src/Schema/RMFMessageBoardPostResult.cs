using System.Xml.Serialization;

namespace sodoff.Schema;

[XmlRoot(ElementName = "RMFMessageBoardPostResult")]
[Serializable]
public class RMFMessageBoardPostResult {
    public int ErrorID;
    public int? MessageID;
    public DateTime CreateTime;
    public DateTime? UpdateDate;
    public string ResponseID;
    public int MaxResult;
    public MessageResultStatus resultStatus = MessageResultStatus.FAILED;
    public string filteredMessage;
    public string originalMessage;
}

public enum MessageResultStatus {
    PASSED = 0,
    FAILED = 2,
    BLOCKED = 3,
    ChatBanned = 4,
    ChatNotAllowed = 5,
    NoPermission = 6
}
