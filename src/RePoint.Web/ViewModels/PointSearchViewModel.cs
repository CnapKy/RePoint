using RePoint.Data;
using RePoint.Data.Entities;
namespace RePoint.Web.ViewModels;
public class PointSearchViewModel
{
    public const int CityMaxLength = 120;

    public string? City { get; set; }
    public int? MaterialId { get; set; }
    public string? CityError { get; set; }
    public string? MaterialError { get; set; }
    public IReadOnlyList<CollectionPoint> Points { get; set; } = Array.Empty<CollectionPoint>();
    public IReadOnlyList<MaterialCatalogItem> Materials { get; init; } = [];
    public IReadOnlyList<string> Cities { get; init; } = [];

    public IReadOnlyList<string> Suggestions { get; init; } = [];

    public bool HasErrors => CityError is not null || MaterialError is not null;
    public bool HasFilters => !string.IsNullOrEmpty(City) || MaterialId.HasValue || HasErrors;
}
