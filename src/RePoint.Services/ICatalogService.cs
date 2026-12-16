using RePoint.Data;
using RePoint.Data.Entities;

namespace RePoint.Services;

public interface ICatalogService
{
    Task<CatalogTotals> GetTotalsAsync(CancellationToken ct);
    Task<IReadOnlyList<Campaign>> GetCampaignsAsync(CancellationToken ct);
    Task<IReadOnlyList<Material>> GetMaterialsAsync(CancellationToken ct);
    Task<IReadOnlyList<MaterialCatalogItem>> GetMaterialCatalogAsync(CancellationToken ct);
    Task<IReadOnlyList<CollectionPoint>> SearchPointsAsync(string? city, int? materialId, CancellationToken ct);
    Task<CollectionPoint?> GetPointAsync(int id, CancellationToken ct);
}

public sealed record CatalogTotals(int ActivePoints, int MaterialTypes, int Campaigns);
