using System.Xml.Serialization;

namespace sodoff.Schema;

[XmlRoot(ElementName = "AvatarData", Namespace = "")]
[Serializable]
public class AvatarData
{
	[XmlElement(ElementName = "IsSuggestedAvatarName", IsNullable = true)]
    public bool? IsSuggestedAvatarName { get; set; }

    public int? Id;

	public string DisplayName;

	[XmlElement(ElementName = "Part")]
	public AvatarDataPart[] Part;

	[XmlElement(ElementName = "Gender")]
	public Gender GenderType;

	[XmlElement(ElementName = "UTD", IsNullable = true)]
	public bool? SetUserNameToDisplayName;

    // Profile response only. Clan membership is resolved by the server, never
    // trusted from avatar XML supplied by the client or stored in the database.
    private Group? profileGroup;

    [XmlElement(ElementName = "_Group", IsNullable = false)]
    [System.Text.Json.Serialization.JsonIgnore]
    public Group? _Group {
        get => profileGroup;
        set { /* Ignore client-supplied membership during deserialization. */ }
    }

    internal void SetProfileGroup(Group? group) {
        profileGroup = group;
    }
}
