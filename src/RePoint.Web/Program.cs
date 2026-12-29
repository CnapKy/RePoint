using System.Threading.RateLimiting;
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
    options.AccessDeniedPath = "/Home/Error/403";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        HttpMethods.IsPost(context.Request.Method)
            ? RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) })
            : RateLimitPartition.GetNoLimiter("read"));
});
builder.Services.AddRePointServices();
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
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
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data: https://tile.openstreetmap.org; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    headers["Permissions-Policy"] = "geolocation=(self), camera=(), microphone=()";
    await next();
});
app.UseWhen(c => c.Request.Path.StartsWithSegments("/css") || c.Request.Path.StartsWithSegments("/js")
    || c.Request.Path.StartsWithSegments("/vendor") || c.Request.Path.StartsWithSegments("/icons"),
    assets => assets.UseResponseCompression());
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl =
        c.Context.Request.Query.ContainsKey("v") ? "public,max-age=31536000,immutable" : "public,max-age=86400"
});
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();
var site = builder.Configuration["PublicOrigin"]?.TrimEnd('/');
if (Uri.TryCreate(site, UriKind.Absolute, out var origin) && origin.Scheme == "https"
    && origin.GetLeftPart(UriPartial.Authority) == site && origin.UserInfo.Length == 0)
{
    var pages = new[] { "/", "/Points", "/Materials", "/Campaigns", "/Guide", "/Home/Sources" };
    var links = string.Concat(pages.Select(path => $"<url><loc>{site}{path}</loc></url>"));
    app.MapGet("/sitemap.xml", () => Results.Text($"<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">{links}</urlset>", "application/xml"));
    app.MapGet("/robots.txt", () => Results.Text($"User-agent: *\nDisallow: /Identity/\nDisallow: /Manage\nDisallow: /Desk\nDisallow: /Requests\nSitemap: {site}/sitemap.xml\n"));
}
else app.MapGet("/robots.txt", () => Results.Text("User-agent: *\nDisallow: /\n"));
app.Run();

public partial class Program { }
