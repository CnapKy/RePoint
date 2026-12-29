using System.Data;
using Microsoft.EntityFrameworkCore;
using RePoint.Data.Entities;

namespace RePoint.Data;

internal sealed class HandoverRepository(ApplicationDbContext db) : IHandoverRepository
{
    public Task<int> CountForUserAsync(string userId, CancellationToken ct)
        => db.HandoverRequests.CountAsync(request => request.UserId == userId, ct);

    public async Task<IReadOnlyList<HandoverRequest>> ListForUserAsync(
        string userId, int offset, int limit, CancellationToken ct)
        => await db.HandoverRequests.AsNoTracking().Where(request => request.UserId == userId)
            .Include(request => request.CollectionPoint)
            .Include(request => request.Material)
            .Include(request => request.ConfirmedDelivery)
            .OrderByDescending(request => request.SubmittedAtUtc)
            .ThenByDescending(request => request.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CatalogOption>> ListActivePointsAsync(CancellationToken ct)
        => await db.CollectionPoints.AsNoTracking()
            .Where(point => point.IsActive && !point.IsDirectoryOnly)
            .OrderBy(point => point.Name)
            .ThenBy(point => point.Id)
            .Select(point => new CatalogOption(point.Id, point.Name))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CatalogOption>> ListAcceptedMaterialsAsync(int pointId, CancellationToken ct)
        => await AcceptedMaterials(pointId)
            .OrderBy(link => link.Material.Name)
            .ThenBy(link => link.MaterialId)
            .Select(link => new CatalogOption(link.MaterialId, link.Material.Name))
            .ToListAsync(ct);

    public async Task<bool> TryAddAsync(HandoverRequest request, CancellationToken ct)
    {
        // Keep the point and material eligible until the request is saved.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await AcceptedMaterials(request.CollectionPointId).AnyAsync(link => link.MaterialId == request.MaterialId, ct))
            return false;

        db.HandoverRequests.Add(request);
        db.Notifications.Add(new Notification { UserId = request.UserId, Message = "Подадена е нова заявка за предаване." });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (request.SubmissionId != null &&
            e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            await transaction.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            if (await db.HandoverRequests.AnyAsync(r => r.UserId == request.UserId &&
                r.SubmissionId == request.SubmissionId && r.CollectionPointId == request.CollectionPointId &&
                r.MaterialId == request.MaterialId && r.EstimatedKg == request.EstimatedKg && r.Note == request.Note, ct))
                return true;
            return false;
        }
        await transaction.CommitAsync(ct);
        return true;
    }

    private IQueryable<PointMaterial> AcceptedMaterials(int pointId)
        => db.PointMaterials.AsNoTracking()
            .Where(link => link.CollectionPointId == pointId && link.IsAccepted && link.CollectionPoint.IsActive && !link.CollectionPoint.IsDirectoryOnly);
}
