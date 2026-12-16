using RePoint.Data.Entities;

namespace RePoint.Data;

public interface IHandoverRepository
{
    Task<int> CountForUserAsync(string userId, CancellationToken ct);
    Task<IReadOnlyList<HandoverRequest>> ListForUserAsync(string userId, int offset, int limit, CancellationToken ct);
    Task<IReadOnlyList<CatalogOption>> ListActivePointsAsync(CancellationToken ct);
    Task<IReadOnlyList<CatalogOption>> ListAcceptedMaterialsAsync(int pointId, CancellationToken ct);
    Task<bool> TryAddAsync(HandoverRequest request, CancellationToken ct);
}

public sealed record CatalogOption(int Id, string Name);
