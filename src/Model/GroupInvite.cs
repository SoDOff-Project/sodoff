using System.ComponentModel.DataAnnotations;

namespace sodoff.Model;

public class GroupInvite {
    [Key]
    public int Id { get; set; }

    // invited viking
    public int VikingId { get; set; }

    public int GroupId { get; set; }

    public int FromVikingId { get; set; }

    // client can delete the message from its queue while the invite is still visible for player, so it can be still accepted
    public bool IsDeleted { get; set; }

    public DateTime CreateDate { get; set; }

    public virtual Viking Viking { get; set; } = null!;
    public virtual Group Group { get; set; } = null!;
    public virtual Viking FromViking { get; set; } = null!;
}
