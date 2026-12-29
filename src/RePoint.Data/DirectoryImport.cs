using Microsoft.EntityFrameworkCore;
using RePoint.Data.Entities;

namespace RePoint.Data;

public sealed record DirectoryNode(long Id, decimal Lat, decimal Lon, string[] Tags);

public sealed class DirectoryImport(ApplicationDbContext db)
{
    public async Task<int> ImportSofiaAsync(DirectoryNode[] nodes, DateTime checkedUtc, CancellationToken ct)
    {
        if (nodes.Length is < 1 or > 1000 || nodes.DistinctBy(n => n.Id).Count() != nodes.Length ||
            nodes.Any(n => n.Id < 1 || n.Lat is < 42.6m or > 42.8m || n.Lon is < 23.2m or > 23.5m ||
                n.Tags is null || !n.Tags.Contains("glass_bottles")))
            throw new InvalidDataException("Провери идентификаторите, координатите и материалите.");

        var materials = await db.Materials.ToDictionaryAsync(m => m.Code, ct);
        var existing = await db.CollectionPoints.Include(p => p.AcceptedMaterials)
            .Where(p => p.SourceKey != null).ToDictionaryAsync(p => p.SourceKey!, ct);
        foreach (var node in nodes)
        {
            var key = $"osm:{node.Id}";
            if (!existing.TryGetValue(key, out var point))
            {
                point = new CollectionPoint { SourceKey = key, City = "София", Name = $"Контейнери №{node.Id}",
                    Address = "Виж позицията на картата", OpeningHours = "Няма данни", IsDirectoryOnly = true };
                db.CollectionPoints.Add(point);
            }
            if (!point.IsDirectoryOnly || point.CheckedUtc > checkedUtc) continue;
            point.Latitude = decimal.Round(node.Lat, 6);
            point.Longitude = decimal.Round(node.Lon, 6);
            point.CheckedUtc = checkedUtc;
            var codes = new HashSet<string> { "GLASS" };
            foreach (var tag in node.Tags)
            {
                switch (tag)
                {
                    case "paper": case "cardboard": case "paper_packaging": codes.Add("PAPER"); break;
                    case "plastic": case "plastic_packaging": case "plastic_bottles": codes.Add("PLASTIC"); break;
                    case "cans": case "metal": case "metal_packaging": codes.Add("METAL"); break;
                }
            }
            var accepted = codes.Select(code => materials[code].Id).ToHashSet();
            foreach (var link in point.AcceptedMaterials)
                link.IsAccepted = accepted.Remove(link.MaterialId);
            foreach (var id in accepted)
                point.AcceptedMaterials.Add(new PointMaterial { MaterialId = id });
        }
        return await db.SaveChangesAsync(ct);
    }
}
