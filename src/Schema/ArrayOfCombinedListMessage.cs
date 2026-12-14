using System.Xml.Serialization;

namespace sodoff.Schema;

[XmlRoot(ElementName = "ArrayOfCombinedListMessage", Namespace = "")]
[Serializable]
public class ArrayOfCombinedListMessage {
    [XmlElement(ElementName = "CombinedListMessage")]
    public CombinedListMessage[] CombinedListMessage;
}
