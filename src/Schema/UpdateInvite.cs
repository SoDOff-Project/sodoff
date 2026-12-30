using System.Xml.Serialization;

namespace sodoff.Schema;

[XmlRoot(ElementName = "UpdateInviteRequest", IsNullable = true)]
[Serializable]
public class UpdateInviteRequest {
    [XmlElement(ElementName = "UserID")]
    public string UserID;

    [XmlElement(ElementName = "GroupID")]
    public string GroupID;

    [XmlElement(ElementName = "FromUserID")]
    public string FromUserID;

    [XmlElement(ElementName = "ProductGroupID")]
    public int? ProductGroupID;

    [XmlElement(ElementName = "ProductID")]
    public int? ProductID;

    [XmlElement(ElementName = "Message")]
    public string Message;

    [XmlElement(ElementName = "StatusID")]
    public GroupJoinRequestStatus StatusID;
}

[XmlRoot(ElementName = "UpdateInviteResult", IsNullable = true)]
[Serializable]
public class UpdateInviteResult {
    [XmlElement(ElementName = "Success")]
    public bool Success;

    [XmlElement(ElementName = "Status")]
    public UpdateInviteStatus Status;
}

// values must be the same as in client
public enum UpdateInviteStatus {
    [XmlEnum("1")]
    Success = 1,
    [XmlEnum("2")]
    Error,
    [XmlEnum("3")]
    InviteNotFound,
    [XmlEnum("4")]
    InvalidInviteStatus
}
