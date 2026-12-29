using System.ComponentModel.DataAnnotations;
namespace RePoint.Data.Entities;
public class CollectionPoint
{
    public int Id { get; set; }
    [Required, MaxLength(120)] public string Name { get; set; } = string.Empty;
    [Required, MaxLength(120)] public string City { get; set; } = string.Empty;
    [Required, MaxLength(250)] public string Address { get; set; } = string.Empty;
    [Required, MaxLength(250)] public string OpeningHours { get; set; } = string.Empty;
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    [MaxLength(100)] public string? SourceKey { get; set; }
    public DateTime? CheckedUtc { get; set; }
    [MaxLength(450)] public string? OperatorId { get; set; }
    public bool IsDirectoryOnly { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<PointMaterial> AcceptedMaterials { get; set; } = new List<PointMaterial>();
}
