using System.ComponentModel.DataAnnotations;

namespace RePoint.Data.Entities;

public sealed class DisposalRule
{
    public int Id { get; set; }
    [MaxLength(100)] public required string Name { get; set; }
    [MaxLength(250)] public required string Tags { get; set; }
    [MaxLength(700)] public required string Tip { get; set; }
    public int? MaterialId { get; set; }
    public Material? Material { get; set; }
}
