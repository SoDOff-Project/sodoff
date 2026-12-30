using Microsoft.EntityFrameworkCore;

namespace sodoff.Model;

// progress of clan in clan achievements, AchievementTaskState is the same thing for vikings
[PrimaryKey(nameof(TaskId), nameof(GroupId))]
public class GroupAchievementTaskState {
    public int GroupId { get; set; }

    public int TaskId { get; set; }

    public int Points { get; set; }

    public virtual Group Group { get; set; } = null!;
}
