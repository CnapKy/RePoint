using Microsoft.AspNetCore.Mvc;
using RePoint.Services;

namespace RePoint.Web.Controllers;

public class MaterialsController(ICatalogService catalog) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
        => View(await catalog.GetMaterialCatalogAsync(ct));
}
