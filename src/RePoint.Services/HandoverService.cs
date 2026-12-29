using RePoint.Data;
using RePoint.Data.Entities;

namespace RePoint.Services;

public sealed class HandoverService(IHandoverRepository repository, IHandoverPolicy policy)
{
    private const int PageSize = 12;

    public async Task<HandoverHistory> GetHistoryAsync(string userId, int pageNumber, CancellationToken ct)
    {
        var totalCount = await repository.CountForUserAsync(userId, ct);
        var totalPages = Math.Max(1, (totalCount - 1) / PageSize + 1);
        var page = Math.Clamp(pageNumber, 1, totalPages);
        var requests = await repository.ListForUserAsync(userId, (page - 1) * PageSize, PageSize, ct);

        return new HandoverHistory(requests, page, totalPages, totalCount);
    }

    public async Task<SubmitHandoverResult> SubmitAsync(string userId, int pointId, int materialId, decimal estimatedKg,
        CancellationToken ct, Guid? submissionId = null, string? note = null)
    {
        if (!policy.IsValidEstimate(estimatedKg))
            return SubmitHandoverResult.InvalidEstimate;

        var request = new HandoverRequest
        {
            SubmissionId = submissionId ?? Guid.NewGuid(),
            Note = note?.Trim(),
            UserId = userId,
            CollectionPointId = pointId,
            MaterialId = materialId,
            EstimatedKg = estimatedKg
        };

        return await repository.TryAddAsync(request, ct)
            ? SubmitHandoverResult.Submitted
            : SubmitHandoverResult.MaterialUnavailable;
    }

    public Task<IReadOnlyList<CatalogOption>> GetPointsAsync(CancellationToken ct)
        => repository.ListActivePointsAsync(ct);

    public Task<IReadOnlyList<CatalogOption>> GetMaterialsAsync(int pointId, CancellationToken ct)
        => repository.ListAcceptedMaterialsAsync(pointId, ct);
}

public sealed record HandoverHistory(IReadOnlyList<HandoverRequest> Requests, int Page, int TotalPages, int TotalCount);

public enum SubmitHandoverResult
{
    Submitted,
    InvalidEstimate,
    MaterialUnavailable
}
