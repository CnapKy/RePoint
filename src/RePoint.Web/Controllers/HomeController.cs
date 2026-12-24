using Microsoft.AspNetCore.Mvc;
using RePoint.Services;
using RePoint.Web.ViewModels;
namespace RePoint.Web.Controllers;
public class HomeController(ICatalogService catalog) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var totals = await catalog.GetTotalsAsync(ct);
        return View(new HomeViewModel
        {
            ActivePoints = totals.ActivePoints,
            Search = new PointSearchViewModel
            {
                Materials = await catalog.GetMaterialCatalogAsync(ct),
                Cities = await catalog.GetActiveCitiesAsync(ct)
            },
            Campaigns = totals.Campaigns
        });
    }

    [Route("Home/Error/{code:int}")]
    public IActionResult Error(int code)
    {
        if (code is < 400 or > 599)
            return NotFound();

        Response.StatusCode = code;
        return code switch
        {
            404 or 500 => View($"Error{code}"),
            400 => StatusCode(code, "Невалидна заявка."),
            403 => StatusCode(code, "Достъпът е отказан."),
            _ => StatusCode(code, "Заявката не може да бъде обработена.")
        };
    }
}
