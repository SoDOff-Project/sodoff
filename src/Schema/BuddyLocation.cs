using System.Xml.Serialization;

namespace sodoff.Schema;

// where the visited player is, client uses this to connect to the same zone and room
[XmlRoot(ElementName = "BuddyLocation", Namespace = "", IsNullable = true)]
[Serializable]
public class BuddyLocation {
    [XmlElement(ElementName = "UserID")]
    public string UserID;

    [XmlElement(ElementName = "Server")]
    public string Server;

    [XmlElement(ElementName = "Zone")]
    public string Zone;

    [XmlElement(ElementName = "Room")]
    public string Room;

    [XmlElement(ElementName = "MultiplayerID")]
    public int MultiplayerID;

    [XmlElement(ElementName = "ServerVersion")]
    public string ServerVersion;

    [XmlElement(ElementName = "AppName")]
    public string AppName;
}
