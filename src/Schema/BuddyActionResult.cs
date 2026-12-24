using System.Xml.Serialization;

namespace sodoff.Schema;

[XmlRoot(ElementName = "BuddyActionResult", Namespace = "")]
[Serializable]
public class BuddyActionResult {
    [XmlElement(ElementName = "Result")]
    public BuddyActionResultType Result;

    [XmlElement(ElementName = "Status")]
    public BuddyStatus Status;

    [XmlElement(ElementName = "BuddyUserID")]
    public string BuddyUserID;
}
