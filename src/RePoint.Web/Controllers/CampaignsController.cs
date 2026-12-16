using Microsoft.AspNetCore.Mvc;
using RePoint.Services;
using RePoint.Web.ViewModels;

namespace RePoint.Web.Controllers;

public class CampaignsController(ICatalogService catalog) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
        => View(new CampaignListViewModel { Campaigns = await catalog.GetCampaignsAsync(ct) });
}
