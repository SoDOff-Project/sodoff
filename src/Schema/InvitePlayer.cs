using System.Xml.Serialization;

namespace sodoff.Schema;

[XmlRoot(ElementName = "InvitePlayerRequest", IsNullable = true)]
[Serializable]
public class InvitePlayerRequest {
    [XmlElement(ElementName = "UserID")]
    public string UserID;

    [XmlElement(ElementName = "InviteeIDs")]
    public string[] InviteeIDs;

    [XmlElement(ElementName = "InviteByBuddyCode")]
    public bool InviteByBuddyCode;

    [XmlElement(ElementName = "GroupID")]
    public string GroupID;

    [XmlElement(ElementName = "ProductGroupID")]
    public int? ProductGroupID;

    [XmlElement(ElementName = "ProductID")]
    public int? ProductID;
}

[XmlRoot(ElementName = "InvitePlayerResult", IsNullable = true)]
[Serializable]
public class InvitePlayerResult {
    [XmlElement(ElementName = "Success")]
    public bool Success;

    [XmlElement(ElementName = "InviterStatus")]
    public InvitePlayerStatus InviterStatus;

    [XmlElement(ElementName = "InviteeStatus")]
    public InvitePlayerPlayerResult[] InviteeStatus;
}

[Serializable]
public class InvitePlayerPlayerResult {
    [XmlElement(ElementName = "InviteeID")]
    public string InviteeID;

    [XmlElement(ElementName = "Status")]
    public InvitePlayerStatus Status;
}

// values must be the same as in client, it selects the shown text by them
public enum InvitePlayerStatus {
    [XmlEnum("1")]
    Success = 1,
    [XmlEnum("2")]
    Error,
    [XmlEnum("3")]
    InviterNotMemberOfTheGroup,
    [XmlEnum("4")]
    InviterHasNoPermission,
    [XmlEnum("5")]
    InviteeAlreadyMemberOfTheGroup,
    [XmlEnum("6")]
    InviteeListIsEmpty,
    [XmlEnum("7")]
    InvalidBuddyCode,
    [XmlEnum("8")]
    InviteAlreadySent
}
