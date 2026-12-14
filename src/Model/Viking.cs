using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using sodoff.Schema;

namespace sodoff.Model;

[Index(nameof(Uid), IsUnique = true)]
public class Viking {
    [Key]
    [JsonIgnore]
    public int Id { get; set; }

    public Guid Uid { get; set; }

    [Required]
    public string Name { get; set; } = null!;

    [Required]
    [JsonIgnore]
    public Guid UserId { get; set; }

    public string? AvatarSerialized { get; set; }

    [JsonIgnore]
    public int? SelectedDragonId { get; set; }

    [JsonIgnore]
    public virtual ICollection<Session> Sessions { get; set; } = null!;
    [JsonIgnore]
    public virtual User User { get; set; } = null!;
    public virtual ICollection<Dragon> Dragons { get; set; } = null!;
    public virtual ICollection<Image> Images { get; set; } = null!;
    public virtual ICollection<MissionState> MissionStates { get; set; } = null!;
    public virtual ICollection<TaskStatus> TaskStatuses { get; set; } = null!;
    public virtual ICollection<AchievementTaskState> AchievementTaskStates { get; set; } = null!;
    public virtual ICollection<Room> Rooms { get; set; } = null!;
    public virtual ICollection<SceneData> SceneData { get; set; } = null!;
    public virtual ICollection<AchievementPoints> AchievementPoints { get; set; } = null!;
    public virtual ICollection<PairData> PairData { get; set; } = null!;
    public virtual ICollection<InventoryItem> InventoryItems { get; set; } = null!;
    public virtual ICollection<GameData> GameData { get; set; } = null!;
    public virtual ICollection<ProfileAnswer> ProfileAnswers { get; set; } = null!;
    public virtual ICollection<SavedData> SavedData { get; set; } = null!;
    public virtual ICollection<Party> Parties { get; set; } = null!;
    [JsonIgnore]
    public virtual ICollection<MMORole> MMORoles { get; set; } = null!;
    public virtual Neighborhood? Neighborhood { get; set; } = null!;
    [JsonIgnore]
    public virtual GroupMember? GroupMembership { get; set; } = null!;
    public virtual ICollection<Rating> Ratings { get; set; } = null!;
    public virtual Dragon? SelectedDragon { get; set; }
    public virtual ICollection<UserMissionData> UserMissions { get; set; } = null!;
    public virtual ICollection<UserBadgeCompleteData> UserBadgesCompleted { get; set; } = null!;
    [JsonIgnore]
    public virtual ICollection<Buddy> Buddies { get; set; } = null!;
    [JsonIgnore]
    public virtual ICollection<Message> MessageBoard { get; set; } = null!;
    [JsonIgnore]
    public virtual ICollection<UserMessage> UserMessages { get; set; } = null!;

    public DateTime? CreationDate { get; set; }
    public DateTime? BirthDate { get; set; }
    public Gender? Gender { get; set; }
    public uint? GameVersion { get; set; }
}
