using System.Xml.Serialization;

namespace sodoff.Schema;

[XmlRoot(ElementName = "Message", Namespace = "")]
[Serializable]
public class Message {
    public int? MessageID;
    public string Creator;
    public MessageLevel MessageLevel;
    public MessageType MessageType;
    public string Content;
    public int? ReplyToMessageID;
    public DateTime CreateTime;
    public DateTime? UpdateDate;
    public int ConversationID;
    public string DisplayAttribute;
    public bool isPrivate;
}

public enum MessageLevel {
    Canned = 1,
    WhiteList
}

public enum MessageType {
    Chat = 1,
    Post,
    News
}
