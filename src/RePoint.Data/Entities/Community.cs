using System.ComponentModel.DataAnnotations;

namespace RePoint.Data.Entities;

public sealed class Favorite
{
    public required string UserId { get; set; }
    public int PointId { get; set; }
    public CollectionPoint Point { get; set; } = null!;
}

public sealed class Participation
{
    public required string UserId { get; set; }
    public int CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;
}

public sealed class ActivityEntry
{
    public int Id { get; set; }
    [MaxLength(450)] public required string ActorId { get; set; }
    [MaxLength(200)] public required string Action { get; set; }
    public DateTime OccurredUtc { get; set; } = DateTime.UtcNow;
}
