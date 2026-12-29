using Microsoft.EntityFrameworkCore;
using RePoint.Data.Entities;

namespace RePoint.Data;

public sealed class CatalogRepository(ApplicationDbContext db)
{
    public Task<int> CountActivePointsAsync(CancellationToken ct)
        => db.CollectionPoints.CountAsync(point => point.IsActive, ct);

    public async Task<IReadOnlyList<string>> ListActiveCitiesAsync(CancellationToken ct)
        => await db.CollectionPoints.Where(point => point.IsActive)
            .Select(point => point.City).Distinct().OrderBy(city => city).ToListAsync(ct);

    public Task<int> CountCampaignsAsync(CancellationToken ct)
        => db.Campaigns.CountAsync(ct);

    public async Task<IReadOnlyList<Campaign>> ListCampaignsAsync(CancellationToken ct)
        => await db.Campaigns.AsNoTracking().Include(c => c.CollectionPoint).OrderByDescending(campaign => campaign.StartsAtUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<MaterialCatalogItem>> ListMaterialCatalogAsync(CancellationToken ct)
        => await db.Materials.AsNoTracking().OrderBy(material => material.Name).ThenBy(material => material.Id)
            .Select(material => new MaterialCatalogItem(material.Id, material.Code, material.Name, material.Description,
                material.CollectionPoints.Count(link => link.IsAccepted && link.CollectionPoint.IsActive)))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CollectionPoint>> SearchPointsAsync(string? city, int? materialId, CancellationToken ct)
    {
        var query = db.CollectionPoints.AsNoTracking().Where(point => point.IsActive);
        if (!string.IsNullOrEmpty(city))
        {
            var matching = db.Set<DisposalRule>().Where(r => r.MaterialId != null &&
                (r.Name.Contains(city) || r.Tags.Contains(city))).Select(r => r.MaterialId);
            query = query.Where(point => point.City.Contains(city) || point.Name.Contains(city) ||
                point.Address.Contains(city) || point.AcceptedMaterials.Any(m => m.IsAccepted &&
                    (m.Material.Name.Contains(city) || matching.Contains(m.MaterialId))));
        }

        if (materialId.HasValue)
            query = query.Where(point => point.AcceptedMaterials.Any(
                link => link.MaterialId == materialId && link.IsAccepted));

        return await query.Include(point => point.AcceptedMaterials.Where(link => link.IsAccepted))
            .ThenInclude(link => link.Material)
            .OrderBy(point => point.IsDirectoryOnly).ThenBy(point => point.City).ThenBy(point => point.Name).ThenBy(point => point.Id)
            .AsSplitQuery().ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> SuggestionsAsync(CancellationToken ct)
        => await db.Set<DisposalRule>().Where(r => r.MaterialId != null).Select(r => r.Name)
            .Union(db.CollectionPoints.Where(p => p.IsActive && !p.IsDirectoryOnly).Select(p => p.Name))
            .OrderBy(x => x).Take(50).ToListAsync(ct);

    public async Task<IReadOnlyList<CollectionPoint>> NearbyAsync(CollectionPoint point, int? material, CancellationToken ct)
    {
        if (point.Latitude == null || point.Longitude == null) return [];
        var accepted = point.AcceptedMaterials.Where(m => m.IsAccepted).Select(m => m.MaterialId).ToArray();
        if (material.HasValue && accepted.Contains(material.Value)) accepted = [material.Value];
        var lat = point.Latitude.Value;
        var lon = point.Longitude.Value;
        // Equirectangular approximation for ordering candidates within a small local area.
        var scale = (decimal)Math.Pow(Math.Cos((double)lat * Math.PI / 180), 2);
        return await db.CollectionPoints.AsNoTracking().Where(p => p.IsActive && p.Id != point.Id &&
            p.Latitude >= lat - 0.05m && p.Latitude <= lat + 0.05m && p.Longitude >= lon - 0.06m &&
            p.Longitude <= lon + 0.06m && p.AcceptedMaterials.Any(a => a.IsAccepted && accepted.Contains(a.MaterialId)))
            .OrderBy(p => (p.Latitude - lat) * (p.Latitude - lat) + (p.Longitude - lon) * (p.Longitude - lon) * scale)
            .ThenBy(p => p.Id).Take(3).ToListAsync(ct);
    }

    public Task<CollectionPoint?> FindActivePointAsync(int id, CancellationToken ct)
        => db.CollectionPoints.AsNoTracking()
            .Include(point => point.AcceptedMaterials).ThenInclude(link => link.Material)
            .FirstOrDefaultAsync(point => point.Id == id && point.IsActive, ct);
}
