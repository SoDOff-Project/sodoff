using System.Xml.Serialization;

namespace sodoff.Schema;

public enum BuddyActionResultType {
    [XmlEnum("0")]
    Unknown,
    [XmlEnum("1")]
    Success,
    [XmlEnum("2")]
    BuddyListFull,
    [XmlEnum("3")]
    FriendBuddyListFull,
    [XmlEnum("4")]
    AlreadyInList,
    [XmlEnum("5")]
    InvalidFriendCode,
    [XmlEnum("6")]
    CannotAddSelf
}
