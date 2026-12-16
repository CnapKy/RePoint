using RePoint.Data;
using RePoint.Data.Entities;

namespace RePoint.Services;

public sealed class CatalogService(CatalogRepository repository) : ICatalogService
{
    public async Task<CatalogTotals> GetTotalsAsync(CancellationToken ct)
        => new(await repository.CountActivePointsAsync(ct),
            await repository.CountMaterialsAsync(ct),
            await repository.CountCampaignsAsync(ct));

    public Task<IReadOnlyList<Campaign>> GetCampaignsAsync(CancellationToken ct)
        => repository.ListCampaignsAsync(ct);

    public Task<IReadOnlyList<Material>> GetMaterialsAsync(CancellationToken ct)
        => repository.ListMaterialsAsync(ct);

    public Task<IReadOnlyList<MaterialCatalogItem>> GetMaterialCatalogAsync(CancellationToken ct)
        => repository.ListMaterialCatalogAsync(ct);

    public Task<IReadOnlyList<CollectionPoint>> SearchPointsAsync(string? city, int? materialId, CancellationToken ct)
        => repository.SearchPointsAsync(city?.Trim(), materialId, ct);

    public Task<CollectionPoint?> GetPointAsync(int id, CancellationToken ct)
        => repository.FindActivePointAsync(id, ct);
}
