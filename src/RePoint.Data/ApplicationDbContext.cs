using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RePoint.Data.Entities;

namespace RePoint.Data;
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
    public DbSet<CollectionPoint> CollectionPoints => Set<CollectionPoint>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<PointMaterial> PointMaterials => Set<PointMaterial>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<HandoverRequest> HandoverRequests => Set<HandoverRequest>();
    public DbSet<ConfirmedDelivery> ConfirmedDeliveries => Set<ConfirmedDelivery>();
    public DbSet<IssueReport> IssueReports => Set<IssueReport>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = "repoint-role-user", Name = "User", NormalizedName = "USER", ConcurrencyStamp = "repoint-role-user" },
            new IdentityRole { Id = "repoint-role-operator", Name = "Operator", NormalizedName = "OPERATOR", ConcurrencyStamp = "repoint-role-operator" },
            new IdentityRole { Id = "repoint-role-organizer", Name = "Organizer", NormalizedName = "ORGANIZER", ConcurrencyStamp = "repoint-role-organizer" },
            new IdentityRole { Id = "repoint-role-administrator", Name = "Administrator", NormalizedName = "ADMINISTRATOR", ConcurrencyStamp = "repoint-role-administrator" }
        );

        b.Entity<CollectionPoint>().HasIndex(p => p.SourceKey).IsUnique();
        b.Entity<CollectionPoint>().HasOne<ApplicationUser>().WithMany()
            .HasForeignKey(p => p.OperatorId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<CollectionPoint>().ToTable(t => t.HasCheckConstraint("CK_Point_Location",
            "([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL AND [Latitude] BETWEEN -90 AND 90 AND [Longitude] BETWEEN -180 AND 180)"));
        b.Entity<HandoverRequest>().HasIndex(r => new { r.UserId, r.SubmissionId }).IsUnique();
        b.Entity<HandoverRequest>().Property(r => r.Status).IsConcurrencyToken();
        b.Entity<Favorite>().HasKey(f => new { f.UserId, f.PointId });
        b.Entity<Favorite>().HasOne<ApplicationUser>().WithMany().HasForeignKey(f => f.UserId);
        b.Entity<Favorite>().HasOne(f => f.Point).WithMany().HasForeignKey(f => f.PointId);
        b.Entity<Participation>().HasKey(f => new { f.UserId, f.CampaignId });
        b.Entity<Participation>().HasOne<ApplicationUser>().WithMany().HasForeignKey(f => f.UserId);
        b.Entity<Participation>().HasOne(f => f.Campaign).WithMany().HasForeignKey(f => f.CampaignId);
        b.Entity<Notification>().HasIndex(n => new { n.UserId, n.CreatedAtUtc });
        b.Entity<ActivityEntry>().HasIndex(a => a.OccurredUtc);

        b.Entity<Campaign>().ToTable(t => t.HasCheckConstraint("CK_Campaigns_Dates", "[EndsAtUtc] >= [StartsAtUtc]"));
        b.Entity<HandoverRequest>().ToTable(t => t.HasCheckConstraint(
            "CK_HandoverRequests_EstimatedKg", "[EstimatedKg] BETWEEN 0.001 AND 500"));
        b.Entity<ConfirmedDelivery>().ToTable(t => t.HasCheckConstraint(
            "CK_ConfirmedDeliveries_ActualKg", "[ActualKg] > 0"));
        b.Entity<Material>().HasIndex(x => x.Code).IsUnique();
        b.Entity<CollectionPoint>().HasIndex(x => new { x.City, x.IsActive });
        b.Entity<CollectionPoint>().Property(x => x.Latitude).HasPrecision(9, 6);
        b.Entity<CollectionPoint>().Property(x => x.Longitude).HasPrecision(9, 6);
        b.Entity<PointMaterial>().HasKey(x => new { x.CollectionPointId, x.MaterialId });
        b.Entity<PointMaterial>().HasOne(x => x.CollectionPoint).WithMany(x => x.AcceptedMaterials)
            .HasForeignKey(x => x.CollectionPointId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<PointMaterial>().HasOne(x => x.Material).WithMany(x => x.CollectionPoints)
            .HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Campaign>().HasOne(x => x.CollectionPoint).WithMany()
            .HasForeignKey(x => x.CollectionPointId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<HandoverRequest>().Property(x => x.EstimatedKg).HasPrecision(12, 3);
        b.Entity<HandoverRequest>().HasIndex(x => new { x.UserId, x.SubmittedAtUtc });
        b.Entity<HandoverRequest>().Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Entity<HandoverRequest>().HasOne(x => x.User).WithMany(x => x.HandoverRequests)
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<HandoverRequest>().HasOne(x => x.CollectionPoint).WithMany()
            .HasForeignKey(x => x.CollectionPointId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<HandoverRequest>().HasOne(x => x.Material).WithMany()
            .HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<HandoverRequest>().HasOne<PointMaterial>().WithMany()
            .HasForeignKey(x => new { x.CollectionPointId, x.MaterialId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ConfirmedDelivery>().Property(x => x.ActualKg).HasPrecision(12, 3);
        b.Entity<ConfirmedDelivery>().HasIndex(x => x.HandoverRequestId).IsUnique();
        b.Entity<ConfirmedDelivery>().HasOne(x => x.HandoverRequest).WithOne(x => x.ConfirmedDelivery)
            .HasForeignKey<ConfirmedDelivery>(x => x.HandoverRequestId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ConfirmedDelivery>().HasOne(x => x.OperatorUser).WithMany()
            .HasForeignKey(x => x.OperatorUserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<IssueReport>().HasOne(x => x.CollectionPoint).WithMany()
            .HasForeignKey(x => x.CollectionPointId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<IssueReport>().HasOne<ApplicationUser>().WithMany()
            .HasForeignKey(x => x.SubmittedByUserId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Notification>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<DisposalRule>().HasData(
            new DisposalRule { Id = 1, Name = "Пластмасова бутилка", Tags = "PET вода пластмаса шише бутилки", MaterialId = 2, Tip = "Изпразни и смачкай бутилката. Провери маркировката на контейнера за опаковки." },
            new DisposalRule { Id = 2, Name = "Батерия", Tags = "батерии акумулаторни", MaterialId = 5, Tip = "Потърси специализиран съд за негодни батерии. Не ги смесвай с опаковки." },
            new DisposalRule { Id = 3, Name = "Автомобилна гума", Tags = "стара автомобилна гума гуми автомобилни", MaterialId = null, Tip = "Провери къде общината приема излезли от употреба гуми." },
            new DisposalRule { Id = 4, Name = "Мобилен телефон", Tags = "телефони смартфон GSM електроника", MaterialId = null, Tip = "Изтрий личните си данни и го предай заедно с другата малка електроника в специализиран пункт." },
            new DisposalRule { Id = 5, Name = "Кутия от пица", Tags = "картон кутии за пица хартия", MaterialId = 1, Tip = "Отдели чистия и сух картон. Мазните части и остатъците от храна не са за контейнера за хартия." },
            new DisposalRule { Id = 6, Name = "Стъклен буркан", Tags = "буркани стъкло компот", MaterialId = 3, Tip = "Изпразни буркана и свали капачката. Не добавяй керамика или огледала." },
            new DisposalRule { Id = 7, Name = "Електроуред", Tags = "хладилник пералня уред електроуреди техника", MaterialId = null, Tip = "Провери графика за събиране на електрическо оборудване. Уточни предварително начина на транспортиране." },
            new DisposalRule { Id = 8, Name = "Стари дрехи", Tags = "стар текстил тениска панталон", MaterialId = null, Tip = "Отдели годните за повторна употреба дрехи. Провери условията на специализираните контейнери за текстил." }
        );
        b.Entity<Material>().HasData(
            new Material { Id = 1, Name = "Хартия и картон", Code = "PAPER", Description = "Хартия и картонени опаковки" },
            new Material { Id = 2, Name = "Пластмаса", Code = "PLASTIC", Description = "Пластмасови опаковки" },
            new Material { Id = 3, Name = "Стъкло", Code = "GLASS", Description = "Стъклени опаковки" },
            new Material { Id = 4, Name = "Метал", Code = "METAL", Description = "Метални опаковки" },
            new Material { Id = 5, Name = "Батерии", Code = "BATTERY", Description = "Батерии от домакинството (само специализирани пунктове)" }
        );
        // Тези записи са учебни, НЕ представляват реални пунктове за предаване.
        b.Entity<CollectionPoint>().HasData(
            new CollectionPoint { Id = 1, Name = "Демо пункт – Център", City = "София", Address = "Демонстрационен адрес – не е реален пункт", OpeningHours = "Пон–Пет 09:00–18:00" },
            new CollectionPoint { Id = 2, Name = "Демо пункт – Изток", City = "София", Address = "Демонстрационен адрес – не е реален пункт", OpeningHours = "Пон–Съб 10:00–17:00" }
        );
        b.Entity<PointMaterial>().HasData(
            new PointMaterial { CollectionPointId = 1, MaterialId = 1 },
            new PointMaterial { CollectionPointId = 1, MaterialId = 2 },
            new PointMaterial { CollectionPointId = 2, MaterialId = 3 },
            new PointMaterial { CollectionPointId = 2, MaterialId = 4 }
        );
    }
}
