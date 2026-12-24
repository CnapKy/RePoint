using RePoint.Data;
using RePoint.Data.Entities;

namespace RePoint.Tests;

internal sealed class HandoverRepositoryStub : IHandoverRepository
{
    public int Count { get; init; }
    public bool MaterialAvailable { get; init; }
    public string? CountUserId { get; private set; }
    public (string UserId, int Offset, int Limit) ListCall { get; private set; }
    public HandoverRequest? SubmittedRequest { get; private set; }

    public Task<int> CountForUserAsync(string userId, CancellationToken ct)
    {
        CountUserId = userId;
        return Task.FromResult(Count);
    }

    public Task<IReadOnlyList<HandoverRequest>> ListForUserAsync(
        string userId, int offset, int limit, CancellationToken ct)
    {
        ListCall = (userId, offset, limit);
        return Task.FromResult<IReadOnlyList<HandoverRequest>>([]);
    }

    public Task<bool> TryAddAsync(HandoverRequest request, CancellationToken ct)
    {
        SubmittedRequest = request;
        return Task.FromResult(MaterialAvailable);
    }

    public Task<IReadOnlyList<CatalogOption>> ListActivePointsAsync(CancellationToken ct)
        => Task.FromResult<IReadOnlyList<CatalogOption>>([new(1, "Център"), new(2, "Изток")]);

    public Task<IReadOnlyList<CatalogOption>> ListAcceptedMaterialsAsync(int pointId, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<CatalogOption>>(pointId switch
        {
            1 => [new(1, "Хартия")],
            2 => [new(3, "Стъкло")],
            _ => []
        });
}
