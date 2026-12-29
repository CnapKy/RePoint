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
            Locations = (await catalog.SearchPointsAsync(null, null, ct)).Where(p => p.Latitude.HasValue && p.Longitude.HasValue).ToArray(),
            Events = (await catalog.GetCampaignsAsync(ct)).Where(c => c.EndsAtUtc >= DateTime.UtcNow).OrderBy(c => c.StartsAtUtc).Take(3).ToArray(),
            ActivePoints = totals.ActivePoints,
            Search = new PointSearchViewModel
            {
                Materials = await catalog.GetMaterialCatalogAsync(ct),
                Cities = await catalog.GetActiveCitiesAsync(ct),
                Suggestions = await catalog.SuggestionsAsync(ct)
            },
            Campaigns = totals.Campaigns
        });
    }

    public IActionResult Sources() => View();

    [Route("Home/Error/{code:int}")]
    public IActionResult Error(int code)
    {
        if (code is < 400 or > 599)
            return NotFound();

        Response.StatusCode = code;
        return code switch
        {
            403 or 404 or 500 => View($"Error{code}"),
            400 => StatusCode(code, "Невалидна заявка."),
            _ => StatusCode(code, "Заявката не може да бъде обработена.")
        };
    }
}
