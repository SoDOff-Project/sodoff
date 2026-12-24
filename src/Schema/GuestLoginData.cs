using System.Xml.Serialization;

namespace sodoff.Schema;

[XmlRoot(ElementName = "GuestLoginData", IsNullable = true)]
[Serializable]
public class GuestLoginData : LoginData {
    [XmlElement(ElementName = "SubscriptionID")]
    public int SubscriptionID;
}
