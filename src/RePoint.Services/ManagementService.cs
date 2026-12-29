using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RePoint.Data;
using RePoint.Data.Entities;

namespace RePoint.Services;

public sealed record Overview(int Users, int Pending, List<CollectionPoint> Points, List<Material> Materials,
    List<IssueReport> Issues, List<ActivityEntry> Log, List<Contribution> Summary, int Days);
public sealed record LocationEdit(int Id, string Name, string City, string Address, string Hours,
    decimal? Latitude, decimal? Longitude, string? OperatorId, int[] Materials, bool Active);

public sealed class ManagementService(ApplicationDbContext db, CommunityService community)
{
    public Task<List<CollectionPoint>> PointsAsync(CancellationToken ct)
        => db.CollectionPoints.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct);

    public Task<List<Material>> MaterialsAsync(CancellationToken ct)
        => db.Materials.AsNoTracking().OrderBy(m => m.Name).ToListAsync(ct);

    public Task<CollectionPoint?> PointAsync(int id, CancellationToken ct)
        => db.CollectionPoints.AsNoTracking().Include(p => p.AcceptedMaterials)
            .SingleOrDefaultAsync(p => p.Id == id && !p.IsDirectoryOnly, ct);

    public async Task<Overview> OverviewAsync(int days, CancellationToken ct)
    {
        if (days is not (7 or 30 or 365)) days = 0;
        return new Overview(await db.Users.CountAsync(ct),
            await db.HandoverRequests.CountAsync(r => r.Status == HandoverStatus.Submitted, ct),
            await PointsAsync(ct), await MaterialsAsync(ct),
            await db.IssueReports.Where(i => i.Status == "Open").OrderBy(i => i.Id).Take(50).AsNoTracking().ToListAsync(ct),
            await db.Set<ActivityEntry>().OrderByDescending(a => a.Id).Take(30).AsNoTracking().ToListAsync(ct),
            await community.TotalsAsync(null, days == 0 ? null : DateTime.UtcNow.AddDays(-days), ct), days);
    }

    public async Task<bool> SavePointAsync(LocationEdit edit, string actor, CancellationToken ct)
    {
        if (!Valid(edit.Name, 120) || !Valid(edit.City, 120) || !Valid(edit.Address, 250) || !Valid(edit.Hours, 250)
            || edit.Latitude.HasValue != edit.Longitude.HasValue || edit.Latitude is < -90 or > 90
            || edit.Longitude is < -180 or > 180 || edit.Materials.Length == 0
            || await db.Materials.CountAsync(m => edit.Materials.Contains(m.Id), ct) != edit.Materials.Length) return false;
        if (edit.OperatorId != null && !await db.UserRoles.AnyAsync(r => r.UserId == edit.OperatorId &&
            r.RoleId == "repoint-role-operator", ct)) return false;
        var point = edit.Id == 0 ? new CollectionPoint() : await db.CollectionPoints.Include(p => p.AcceptedMaterials)
            .SingleOrDefaultAsync(p => p.Id == edit.Id && !p.IsDirectoryOnly, ct);
        if (point == null) return false;
        if (edit.Id == 0) db.Add(point);
        else if (await db.HandoverRequests.AnyAsync(r => r.CollectionPointId == edit.Id && r.Status == HandoverStatus.Submitted &&
                (!edit.Active || !edit.Materials.Contains(r.MaterialId)), ct)) return false;
        point.Name = edit.Name.Trim();
        point.City = edit.City.Trim();
        point.Address = edit.Address.Trim();
        point.OpeningHours = edit.Hours.Trim();
        point.Latitude = edit.Latitude;
        point.Longitude = edit.Longitude;
        point.OperatorId = edit.OperatorId;
        point.IsActive = edit.Active;
        var links = edit.Materials.ToHashSet();
        foreach (var link in point.AcceptedMaterials) link.IsAccepted = links.Remove(link.MaterialId);
        foreach (var id in links) point.AcceptedMaterials.Add(new PointMaterial { MaterialId = id });
        return await SaveAsync(actor, $"Пункт · {point.Name}", ct);
    }

    public async Task<bool> MaterialAsync(int id, string name, string? description, string actor, CancellationToken ct)
    {
        if (!Valid(name, 80) || description?.Length > 500 || await db.Materials.AnyAsync(
            m => m.Id != id && m.Name == name.Trim(), ct)) return false;
        var item = id == 0 ? new Material { Code = Guid.NewGuid().ToString("N")[..24] } : await db.Materials.FindAsync([id], ct);
        if (item == null) return false;
        if (id == 0) db.Add(item);
        item.Name = name.Trim();
        item.Description = description?.Trim();
        return await SaveAsync(actor, $"Материал · {item.Name}", ct);
    }

    public async Task<bool> ResolveAsync(int id, string actor, CancellationToken ct)
    {
        var issue = await db.IssueReports.SingleOrDefaultAsync(i => i.Id == id && i.Status == "Open", ct);
        if (issue == null) return false;
        issue.Status = "Resolved";
        if (issue.SubmittedByUserId is {} user)
            db.Notifications.Add(new Notification { UserId = user, Message = $"Сигнал №{id} е обработен." });
        return await SaveAsync(actor, $"Обработен сигнал №{id}", ct);
    }

    public async Task<bool> PublishAsync(string title, string description, DateTime? start, DateTime? end, int point,
        string actor, CancellationToken ct)
    {
        if (!Valid(title, 160) || !Valid(description, 1000) || start == null || end == null || end <= start ||
            end <= DateTime.UtcNow || !await db.CollectionPoints.AnyAsync(p => p.Id == point && p.IsActive, ct) ||
            await db.Campaigns.AnyAsync(c => c.Title == title.Trim() && c.StartsAtUtc == start, ct)) return false;
        db.Add(new Campaign { Title = title.Trim(), Description = description.Trim(), StartsAtUtc = start.Value,
            EndsAtUtc = end.Value, CollectionPointId = point });
        return await SaveAsync(actor, $"Кампания · {title.Trim()}", ct);
    }

    public async Task<bool> RoleAsync(UserManager<ApplicationUser> users, string email, string role, bool grant,
        string actor, CancellationToken ct)
    {
        if (role is not ("Operator" or "Organizer") || !Valid(email, 256)) return false;
        var user = await users.FindByNameAsync(email.Trim());
        if (user == null || user.Id == actor || await users.IsInRoleAsync(user, role) == grant) return false;
        if (!grant && role == "Operator" && await db.CollectionPoints.AnyAsync(p => p.OperatorId == user.Id, ct)) return false;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var result = grant ? await users.AddToRoleAsync(user, role) : await users.RemoveFromRoleAsync(user, role);
        if (!result.Succeeded || !(await users.UpdateSecurityStampAsync(user)).Succeeded) return false;
        await SaveAsync(actor, $"{(grant ? "Добавена" : "Свалена")} роля {role} · {user.Id}", ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public Task<List<DisposalRule>> GuideAsync(CancellationToken ct)
        => db.Set<DisposalRule>().AsNoTracking().Include(x => x.Material).OrderBy(x => x.Name).ToListAsync(ct);

    public async Task<bool> RuleAsync(int id, string name, string tags, string tip, int? materialId,
        string actor, CancellationToken ct)
    {
        if (!Valid(name, 100) || !Valid(tags, 250) || !Valid(tip, 700)
            || (materialId.HasValue && !await db.Materials.AnyAsync(m => m.Id == materialId, ct))
            || await db.Set<DisposalRule>().AnyAsync(r => r.Name == name.Trim() && r.Id != id, ct)) return false;
        var item = id == 0 ? new DisposalRule { Name = name, Tags = tags, Tip = tip }
            : await db.Set<DisposalRule>().FindAsync([id], ct);
        if (item == null) return false;
        if (id == 0) db.Add(item);
        item.Name = name.Trim();
        item.Tags = tags.Trim();
        item.Tip = tip.Trim();
        item.MaterialId = materialId;
        return await SaveAsync(actor, $"Помощник · {item.Name}", ct);
    }

    private static bool Valid(string? input, int length) => !string.IsNullOrWhiteSpace(input) && input.Length <= length;

    private async Task<bool> SaveAsync(string actor, string action, CancellationToken ct)
    {
        db.Add(new ActivityEntry { Action = action, ActorId = actor });
        return await db.SaveChangesAsync(ct) > 0;
    }
}
