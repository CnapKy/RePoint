using System.ComponentModel.DataAnnotations;
namespace RePoint.Data.Entities;
public enum HandoverStatus { Submitted = 0, Confirmed = 1, Cancelled = 2 }
public class HandoverRequest
{
    public Guid? SubmissionId { get; set; }
    [MaxLength(350)] public string? Note { get; set; }
    public DateTime? CancelledUtc { get; set; }
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public int CollectionPointId { get; set; }
    public CollectionPoint CollectionPoint { get; set; } = null!;
    public int MaterialId { get; set; }
    public Material Material { get; set; } = null!;
    public decimal EstimatedKg { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public HandoverStatus Status { get; set; } = HandoverStatus.Submitted;
    public ConfirmedDelivery? ConfirmedDelivery { get; set; }
}
