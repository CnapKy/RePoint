using Microsoft.AspNetCore.Identity;
using RePoint.Web.Areas.Identity;
using RePoint.Data;
using RePoint.Data.Entities;
using RePoint.Services;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("RePointDb")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:RePointDb. Set a local user secret.");

builder.Services.AddRePointData(connectionString);
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false; // Development only: add email confirmation before public deployment.
    options.Password.RequiredLength = 10;
    options.Password.RequireNonAlphanumeric = true;
})
.AddRoles<IdentityRole>()
.AddErrorDescriber<BulgarianIdentityErrors>()
.AddRePointStores();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});
builder.Services.AddRePointServices();
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();
if (args.Contains("--import-sofia"))
{
    using var scope = app.Services.CreateScope();
    var path = Path.Combine(app.Environment.ContentRootPath, "sofia.json");
    var nodes = System.Text.Json.JsonSerializer.Deserialize<DirectoryNode[]>(await File.ReadAllTextAsync(path),
        System.Text.Json.JsonSerializerOptions.Web) ?? throw new InvalidDataException();
    var imported = await scope.ServiceProvider.GetRequiredService<DirectoryImport>()
        .ImportSofiaAsync(nodes, new DateTime(2026, 12, 29, 11, 22, 36, DateTimeKind.Utc), CancellationToken.None);
    Console.WriteLine($"Променени записи: {imported}");
    return;
}
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error/500");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}
app.UseStatusCodePagesWithReExecute("/Home/Error/{0}");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();
app.Run();

public partial class Program { }
