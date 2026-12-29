using RePoint.Data.Entities;

namespace RePoint.Web.ViewModels;

public sealed record PointDetailsViewModel(CollectionPoint Point, string? CityFilter, int? MaterialFilter)
{
    public IReadOnlyList<CollectionPoint> Nearby { get; init; } = [];
    public int? PreferredMaterialId => Point.AcceptedMaterials.Any(
        item => item.IsAccepted && item.MaterialId == MaterialFilter) ? MaterialFilter : null;
}
