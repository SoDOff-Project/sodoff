using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace sodoff.Model;

// entry of user message queue (buddy requests, etc)
public class UserMessage {
    [Key]
    [JsonIgnore]
    public int Id { get; set; }

    [JsonIgnore]
    public int VikingId { get; set; }

    [JsonIgnore]
    public int? FromVikingId { get; set; }

    public int MessageTypeId { get; set; }
    public string? MemberMessage { get; set; }
    public string? Data { get; set; }
    public bool IsNew { get; set; } = true;
    public bool IsDeleted { get; set; }
    public DateTime CreateDate { get; set; }

    [JsonIgnore]
    public virtual Viking Viking { get; set; } = null!;
    [JsonIgnore]
    public virtual Viking? FromViking { get; set; }
}
