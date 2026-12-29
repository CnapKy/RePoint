using Microsoft.AspNetCore.Mvc;
using RePoint.Services;

namespace RePoint.Web.Controllers;

public sealed class GuideController(ICatalogService catalog, ManagementService management) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewBag.Materials = await catalog.GetMaterialCatalogAsync(ct);
        return View(await management.GuideAsync(ct));
    }
}
