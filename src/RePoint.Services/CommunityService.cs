using Microsoft.EntityFrameworkCore;
using RePoint.Data;
using RePoint.Data.Entities;

namespace RePoint.Services;

public sealed record Contribution(string Material, int Count, decimal Kg);
public sealed record PersonalBoard(int Pending, List<Contribution> Totals, List<CollectionPoint> Favorites,
    List<Notification> Messages, List<Campaign> Events, List<Contribution> Months);

public sealed class CommunityService(ApplicationDbContext db, IHandoverPolicy policy)
{
    public async Task<PersonalBoard> BoardAsync(string user, CancellationToken ct)
    {
        var deliveries = db.ConfirmedDeliveries.AsNoTracking().Where(d => d.HandoverRequest.UserId == user);
        var months = await deliveries.GroupBy(d => new {
                EF.Functions.AtTimeZone(EF.Functions.AtTimeZone(d.ConfirmedAtUtc, "UTC"), "FLE Standard Time").Year,
                EF.Functions.AtTimeZone(EF.Functions.AtTimeZone(d.ConfirmedAtUtc, "UTC"), "FLE Standard Time").Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count(), Kg = g.Sum(d => d.ActualKg) })
            .OrderByDescending(g => g.Year).ThenByDescending(g => g.Month).Take(12).ToListAsync(ct);
        return new PersonalBoard(
            await db.HandoverRequests.CountAsync(r => r.UserId == user && r.Status == HandoverStatus.Submitted, ct),
            await TotalsAsync(user, null, ct),
            await db.Set<Favorite>().Where(f => f.UserId == user && f.Point.IsActive).Select(f => f.Point).AsNoTracking().ToListAsync(ct),
            await db.Notifications.Where(n => n.UserId == user).OrderByDescending(n => n.Id).Take(30).AsNoTracking().ToListAsync(ct),
            await db.Set<Participation>().Where(p => p.UserId == user).Select(p => p.Campaign).OrderByDescending(c => c.StartsAtUtc).AsNoTracking().ToListAsync(ct),
            months.Select(m => new Contribution($"{m.Month:00}.{m.Year}", m.Count, m.Kg)).ToList());
    }

    public Task<List<Contribution>> TotalsAsync(string? owner, DateTime? since, CancellationToken ct)
        => db.ConfirmedDeliveries.AsNoTracking()
            .Where(d => (owner == null || d.HandoverRequest.UserId == owner) && (since == null || d.ConfirmedAtUtc >= since))
            .GroupBy(d => d.HandoverRequest.Material.Name)
            .Select(g => new Contribution(g.Key, g.Count(), g.Sum(d => d.ActualKg))).ToListAsync(ct);

    public Task<List<HandoverRequest>> QueueAsync(string actor, CancellationToken ct)
        => db.HandoverRequests.AsNoTracking().Include(r => r.Material).Include(r => r.CollectionPoint)
            .Where(r => r.Status == HandoverStatus.Submitted && r.CollectionPoint.OperatorId == actor &&
                r.CollectionPoint.IsActive && !r.CollectionPoint.IsDirectoryOnly && r.UserId != actor)
            .OrderBy(r => r.SubmittedAtUtc).Take(50).ToListAsync(ct);

    public async Task<bool> ChangeAsync(int id, string actor, decimal? actual, CancellationToken ct)
    {
        var request = await db.HandoverRequests.Include(r => r.CollectionPoint).Include(r => r.ConfirmedDelivery)
            .SingleOrDefaultAsync(r => r.Id == id, ct);
        if (request is null || !policy.CanConfirm(request.Status, request.ConfirmedDelivery != null)) return false;
        string message;
        if (actual is decimal kg)
        {
            if (!policy.IsValidEstimate(kg) || request.CollectionPoint.OperatorId != actor ||
                !request.CollectionPoint.IsActive || request.CollectionPoint.IsDirectoryOnly || request.UserId == actor) return false;
            request.Status = HandoverStatus.Confirmed;
            request.ConfirmedDelivery = new ConfirmedDelivery { ActualKg = kg, OperatorUserId = actor };
            message = $"Заявка №{id} е потвърдена. Измерено тегло {kg.ToString("0.###", System.Globalization.CultureInfo.GetCultureInfo("bg-BG"))} кг.";
        }
        else
        {
            if (request.UserId != actor) return false;
            request.Status = HandoverStatus.Cancelled;
            request.CancelledUtc = DateTime.UtcNow;
            message = $"Заявка №{id} е отменена.";
        }
        db.Notifications.Add(new Notification { UserId = request.UserId, Message = message });
        db.Set<ActivityEntry>().Add(new ActivityEntry { ActorId = actor, Action = $"№{id} · {request.Status}" });
        try { await db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        { return false; }
    }

    public async Task<bool> FavoriteAsync(int id, string user, CancellationToken ct)
    {
        var saved = await db.Set<Favorite>().FindAsync([user, id], ct);
        if (saved != null) db.Remove(saved);
        else if (await db.CollectionPoints.AnyAsync(p => p.Id == id && p.IsActive, ct))
            db.Add(new Favorite { UserId = user, PointId = id });
        else return false;
        return await SaveUniqueAsync(ct);
    }

    public async Task<bool> ParticipateAsync(int id, string user, CancellationToken ct)
    {
        if (!await db.Campaigns.AnyAsync(c => c.Id == id && c.EndsAtUtc >= DateTime.UtcNow, ct)) return false;
        var item = await db.Set<Participation>().FindAsync([user, id], ct);
        if (item == null) db.Add(new Participation { UserId = user, CampaignId = id });
        else db.Remove(item);
        return await SaveUniqueAsync(ct);
    }

    public async Task<bool> ReportAsync(int pointId, string user, string text, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 1000 ||
            !await db.CollectionPoints.AnyAsync(p => p.Id == pointId && p.IsActive, ct)) return false;
        db.IssueReports.Add(new IssueReport { CollectionPointId = pointId, Subject = "Неточна информация",
            SubmittedByUserId = user, Description = text.Trim() });
        return await SaveUniqueAsync(ct);
    }

    public Task<int> ReadAsync(string user, CancellationToken ct) => db.Notifications.Where(n => n.UserId == user && !n.IsRead)
        .ExecuteUpdateAsync(set => set.SetProperty(n => n.IsRead, true), ct);

    private async Task<bool> SaveUniqueAsync(CancellationToken ct)
    {
        try { return await db.SaveChangesAsync(ct) > 0; }
        catch (DbUpdateConcurrencyException) { return false; }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        { return false; }
    }
}
