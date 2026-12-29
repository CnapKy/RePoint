using RePoint.Data;
using RePoint.Data.Entities;

namespace RePoint.Services;

public interface ICatalogService
{
    Task<IReadOnlyList<string>> SuggestionsAsync(CancellationToken ct);
    Task<IReadOnlyList<CollectionPoint>> NearbyAsync(CollectionPoint point, int? material, CancellationToken ct);
    Task<CatalogTotals> GetTotalsAsync(CancellationToken ct);
    Task<IReadOnlyList<Campaign>> GetCampaignsAsync(CancellationToken ct);
    Task<IReadOnlyList<string>> GetActiveCitiesAsync(CancellationToken ct);
    Task<IReadOnlyList<MaterialCatalogItem>> GetMaterialCatalogAsync(CancellationToken ct);
    Task<IReadOnlyList<CollectionPoint>> SearchPointsAsync(string? city, int? materialId, CancellationToken ct);
    Task<CollectionPoint?> GetPointAsync(int id, CancellationToken ct);
}

public sealed record CatalogTotals(int ActivePoints, int Campaigns);
