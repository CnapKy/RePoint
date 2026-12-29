using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RePoint.Data;
using RePoint.Data.Entities;
using RePoint.Services;
using RePoint.Web.ViewModels;
using Xunit;

namespace RePoint.Tests;

public sealed class CommunityTests : IDisposable
{
    private readonly ApplicationDbContext db = new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly CommunityService community;
    private readonly ManagementService management;
    private readonly CancellationToken ct = CancellationToken.None;

    public CommunityTests()
    {
        db.Database.EnsureCreated();
        community = new CommunityService(db, new HandoverPolicy());
        management = new ManagementService(db, community);
        db.CollectionPoints.Find(1)!.OperatorId = "op";
        db.Add(new IdentityUserRole<string> { UserId = "op", RoleId = "repoint-role-operator" });
        db.Add(new HandoverRequest { Id = 15, CollectionPointId = 1, MaterialId = 2, EstimatedKg = 100, UserId = "u" });
        db.SaveChanges();
        db.ChangeTracker.Clear();
    }

    [Fact]
    public async Task OnlyAssignedOperatorCanConfirmAndTotalsUseActualWeight()
    {
        Assert.Empty(await community.QueueAsync("other", ct));
        Assert.Single(await community.QueueAsync("op", ct));
        Assert.False(await community.ChangeAsync(15, "other", 2m, ct));
        Assert.False(await community.ChangeAsync(15, "op", 0m, ct));
        Assert.False(await community.ChangeAsync(15, "op", 1.2345m, ct));
        Assert.True(await community.ChangeAsync(15, "op", 1.234m, ct));
        Assert.False(await community.ChangeAsync(15, "op", 2m, ct));
        Assert.False(await community.ChangeAsync(15, "u", null, ct));
        Assert.Empty(await community.QueueAsync("op", ct));
        var entry = Assert.Single(await community.TotalsAsync("u", null, ct));
        Assert.Equal(1.234m, entry.Kg);
        Assert.Equal(1, entry.Count);
        Assert.Empty(await community.TotalsAsync("another", null, ct));
        Assert.Empty(await community.TotalsAsync(null, DateTime.UtcNow.AddDays(1), ct));
        Assert.Equal("u", Assert.Single(db.Notifications).UserId);
        Assert.Equal("op", Assert.Single(db.Set<ActivityEntry>()).ActorId);
    }

    [Fact]
    public async Task CancelIsOwnerOnlyAndTerminal()
    {
        Assert.False(await community.ChangeAsync(15, "stranger", null, ct));
        Assert.True(await community.ChangeAsync(15, "u", null, ct));
        Assert.False(await community.ChangeAsync(15, "op", 2m, ct));
        Assert.False(await community.ChangeAsync(15, "u", null, ct));
        Assert.NotNull(db.HandoverRequests.Find(15)!.CancelledUtc);
        Assert.Empty(db.ConfirmedDeliveries);
    }

    [Fact]
    public async Task FavoritesAndReportsBelongToTheirSubmitters()
    {
        Assert.False(await community.FavoriteAsync(99, "u", ct));
        Assert.True(await community.FavoriteAsync(1, "u", ct));
        Assert.True(await community.FavoriteAsync(1, "v", ct));
        Assert.True(await community.FavoriteAsync(1, "u", ct));
        Assert.Equal("v", Assert.Single(db.Set<Favorite>()).UserId);
        Assert.False(await community.ReportAsync(1, "v", " ", ct));
        Assert.False(await community.ReportAsync(1, "v", new string('x', 1001), ct));
        Assert.True(await community.ReportAsync(1, "v", " Работно време ", ct));
        var issue = Assert.Single(db.IssueReports);
        Assert.Equal("Работно време", issue.Description);
        Assert.True(await management.ResolveAsync(issue.Id, "admin", ct));
        Assert.False(await management.ResolveAsync(issue.Id, "admin", ct));
        Assert.Equal("v", Assert.Single(db.Notifications).UserId);
    }

    [Fact]
    public async Task EventsCheckDatesLocationAndParticipation()
    {
        var day = DateTime.UtcNow.AddDays(3);
        Assert.False(await management.PublishAsync("Тест", "Описание", day, day, 1, "org", ct));
        Assert.False(await management.PublishAsync("Тест", "Описание", day, day.AddHours(1), 555, "org", ct));
        Assert.True(await management.PublishAsync("Тест", "Описание", day, day.AddHours(1), 1, "org", ct));
        Assert.False(await management.PublishAsync("Тест", "Описание", day, day.AddHours(1), 1, "org", ct));
        var campaign = Assert.Single(db.Campaigns);
        Assert.True(await community.ParticipateAsync(campaign.Id, "u", ct));
        Assert.Single(db.Set<Participation>());
        Assert.True(await community.ParticipateAsync(campaign.Id, "u", ct));
        Assert.Empty(db.Set<Participation>());
        campaign.EndsAtUtc = DateTime.UtcNow.AddHours(-1);
        await db.SaveChangesAsync();
        Assert.False(await community.ParticipateAsync(campaign.Id, "u", ct));
    }

    [Fact]
    public async Task ValidateCoordinatesOperatorAndPendingMaterialBeforeChanges()
    {
        var edit = new LocationEdit(1, "Център", "София", "Адрес", "График", 42m, 23m, "op", [2,3], true);
        Assert.False(await management.SavePointAsync(edit with { Latitude = 91 }, "admin", ct));
        Assert.False(await management.SavePointAsync(edit with { Longitude = null }, "admin", ct));
        Assert.False(await management.SavePointAsync(edit with { OperatorId = "u" }, "admin", ct));
        Assert.False(await management.SavePointAsync(edit with { Materials = [1] }, "admin", ct));
        Assert.False(await management.SavePointAsync(edit with { Active = false }, "admin", ct));
        Assert.True(await management.SavePointAsync(edit, "admin", ct));
        var saved = await management.PointAsync(1, ct);
        Assert.NotNull(saved);
        Assert.Equal(new[] {2,3}, saved.AcceptedMaterials.Where(m => m.IsAccepted).Select(m => m.MaterialId).Order());
        Assert.True(await management.SavePointAsync(edit with { Id = 0 }, "admin", ct));
        Assert.Equal(3, (await management.PointsAsync(ct)).Count);
    }

    [Fact]
    public async Task MaterialsAndDashboard()
    {
        Assert.False(await management.MaterialAsync(0, "Метал", null, "admin", ct));
        Assert.False(await management.MaterialAsync(999, "Кабели", null, "admin", ct));
        Assert.True(await management.MaterialAsync(0, "Кабели", null, "admin", ct));
        Assert.True(await management.MaterialAsync(1, "Хартия", "Листове", "admin", ct));
        var summary = await management.OverviewAsync(7, ct);
        Assert.Equal(7, summary.Days);
        Assert.Equal(6, summary.Materials.Count);
        Assert.Equal(1, summary.Pending);
        Assert.Equal(2, summary.Log.Count);
        Assert.Equal(0, (await management.OverviewAsync(-1, ct)).Days);
    }

    [Fact]
    public async Task DirectoryImportIsRepeatableAndCannotReplaceManagedPoints()
    {
        var importer = new DirectoryImport(db);
        var node = new DirectoryNode(777, 42.7m, 23.3m, ["glass_bottles", "paper"]);
        var now = DateTime.UtcNow;
        Assert.True(await importer.ImportSofiaAsync([node], now, ct) > 0);
        Assert.Equal(0, await importer.ImportSofiaAsync([node], now, ct));
        var item = db.CollectionPoints.Single(p => p.IsDirectoryOnly);
        Assert.Null(await management.PointAsync(item.Id, ct));
        Assert.Equal(2, item.AcceptedMaterials.Count);
        await Assert.ThrowsAsync<InvalidDataException>(() => importer.ImportSofiaAsync([node,node], now, ct));
        await Assert.ThrowsAsync<InvalidDataException>(() => importer.ImportSofiaAsync([node with { Lat = 20 }], now, ct));
    }

    [Fact]
    public void AmbiguousAndMissingSofiaTimesNeedExplicitCorrection()
    {
        Assert.Null(LocalTime.ToUtc(new DateTime(2026, 3, 29, 3, 15, 0)));
        Assert.Null(LocalTime.ToUtc(new DateTime(2026, 10, 25, 3, 15, 0)));
        Assert.Equal(10, LocalTime.ToUtc(new DateTime(2026, 1, 7, 12, 0, 0))!.Value.Hour);
    }

    [Fact]
    public async Task DisposalRulesRequireUniqueNamesAndValidMaterials()
    {
        Assert.Equal(8, (await management.GuideAsync(ct)).Count);
        Assert.False(await management.RuleAsync(0, "Батерия", "АА", "Указания", 5, "admin", ct));
        Assert.False(await management.RuleAsync(0, "Кашон", "картон", "Сгъни", 100, "admin", ct));
        Assert.True(await management.RuleAsync(0, "Кашон", "картон", "Сгъни", 1, "admin", ct));
        var carton = (await management.GuideAsync(ct)).Single(r => r.Name == "Кашон");
        Assert.True(await management.RuleAsync(carton.Id, "Кашон", "картон", "Сгъни и предай", 1, "admin", ct));
        Assert.Equal("Сгъни и предай", (await management.GuideAsync(ct)).Single(r => r.Id == carton.Id).Tip);
    }

    [Fact]
    public async Task CatalogMatchesObjectsAndRanksOtherLocationsWithTheSameMaterial()
    {
        var service = new CatalogService(new CatalogRepository(db));
        Assert.Contains("Стъклен буркан", await service.SuggestionsAsync(ct));
        Assert.Equal(2, Assert.Single(await service.SearchPointsAsync(" буркан ", null, ct)).Id);
        Assert.Empty(await service.SearchPointsAsync("буркан", 1, ct));
        Assert.Equal(2, (await service.GetTotalsAsync(ct)).ActivePoints);
        Assert.Equal(5, (await service.GetMaterialCatalogAsync(ct)).Count);
        Assert.Single(await service.GetActiveCitiesAsync(ct));
        Assert.Empty(await service.GetCampaignsAsync(ct));
        var home = await service.GetPointAsync(1, ct);
        Assert.NotNull(home);
        Assert.Empty(await service.NearbyAsync(home, null, ct));
        var importer = new DirectoryImport(db);
        await importer.ImportSofiaAsync([
            new DirectoryNode(11, 42.7m, 23.3m, ["glass_bottles", "paper"]),
            new DirectoryNode(12, 42.701m, 23.3m, ["glass_bottles"]),
            new DirectoryNode(13, 42.702m, 23.3m, ["glass_bottles", "paper"])
        ], DateTime.UtcNow, ct);
        var origin = (await service.SearchPointsAsync("№11", null, ct)).Single();
        Assert.Equal("osm:12", (await service.NearbyAsync(origin, null, ct)).First().SourceKey);
        Assert.Equal("osm:13", Assert.Single(await service.NearbyAsync(origin, 1, ct)).SourceKey);
    }

    public void Dispose() => db.Dispose();
}
