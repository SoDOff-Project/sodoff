using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace sodoff.Model;

// message board post
public class Message {
    [Key]
    [JsonIgnore]
    public int Id { get; set; }

    // owner of the board
    [JsonIgnore]
    public int VikingId { get; set; }

    [JsonIgnore]
    public int FromVikingId { get; set; }

    public int ConversationId { get; set; }
    public int? ReplyToMessageId { get; set; }

    public string Content { get; set; } = null!;
    public int Level { get; set; }
    public string? DisplayAttribute { get; set; }
    public bool IsPrivate { get; set; }
    public DateTime CreateDate { get; set; }

    [JsonIgnore]
    public virtual Viking Viking { get; set; } = null!;
    [JsonIgnore]
    public virtual Viking FromViking { get; set; } = null!;
}
