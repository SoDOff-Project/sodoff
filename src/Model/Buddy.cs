using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using sodoff.Schema;

namespace sodoff.Model;

// one row for each side of the relation, Status is from the point of view of Viking
public class Buddy {
    [Key]
    [JsonIgnore]
    public int Id { get; set; }

    [JsonIgnore]
    public int VikingId { get; set; }

    [JsonIgnore]
    public int BuddyVikingId { get; set; }

    public BuddyStatus Status { get; set; }
    public bool BestBuddy { get; set; }
    public DateTime CreateDate { get; set; }

    [JsonIgnore]
    public virtual Viking Viking { get; set; } = null!;
    [JsonIgnore]
    public virtual Viking BuddyViking { get; set; } = null!;
}
