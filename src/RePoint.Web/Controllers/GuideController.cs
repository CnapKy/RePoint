using Microsoft.AspNetCore.Mvc;
using RePoint.Services;

namespace RePoint.Web.Controllers;

public sealed class GuideController(ICatalogService catalog) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
        => View(await catalog.GetMaterialCatalogAsync(ct));
}
