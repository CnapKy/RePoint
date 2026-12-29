using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RePoint.Services;
using RePoint.Web.ViewModels;

namespace RePoint.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DeskController(CommunityService community) : Controller
{
    private string Owner => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(CancellationToken ct) => View(await community.BoardAsync(Owner, ct));

    [HttpPost]
    public async Task<IActionResult> Favorite(int id, CancellationToken ct)
        => Result(await community.FavoriteAsync(id, Owner, ct), "Списъкът с любими е обновен.");

    [HttpPost]
    public async Task<IActionResult> Report(int id, string text, CancellationToken ct)
        => Result(ModelState.IsValid && await community.ReportAsync(id, Owner, text, ct), "Сигналът е изпратен за проверка.");

    [HttpPost]
    public async Task<IActionResult> Participate(int id, CancellationToken ct)
        => Result(await community.ParticipateAsync(id, Owner, ct), "Участието е обновено.");

    [HttpPost]
    public async Task<IActionResult> Read(CancellationToken ct)
    {
        await community.ReadAsync(Owner, ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        TempData["Notice"] = await community.ChangeAsync(id, Owner, null, ct)
            ? "Заявката е отменена." : "Заявката не може да бъде отменена.";
        return RedirectToAction("Index", "Requests");
    }

    [Authorize(Roles = "Operator")]
    public async Task<IActionResult> Queue(CancellationToken ct) => View(await community.QueueAsync(Owner, ct));

    [HttpPost, Authorize(Roles = "Operator")]
    public async Task<IActionResult> Confirm(int id,
        [ModelBinder(BinderType = typeof(EstimatedWeightModelBinder))] decimal actual, CancellationToken ct)
    {
        TempData["Notice"] = ModelState.IsValid && await community.ChangeAsync(id, Owner, actual, ct)
            ? "Предаването е потвърдено." : "Провери теглото и актуалното състояние на заявката.";
        return RedirectToAction(nameof(Queue));
    }

    [HttpGet]
    public async Task<IActionResult> Export(bool all, CancellationToken ct)
    {
        if (all && !User.IsInRole("Administrator")) return Forbid();
        var rows = await community.TotalsAsync(all ? null : Owner, null, ct);
        var csv = new StringBuilder("Материал;Предавания;Килограми\r\n");
        foreach (var row in rows)
        {
            var name = row.Material.Replace("\"", "\"\"").ReplaceLineEndings(" ").Trim();
            if (name.Length > 0 && "=+-@".Contains(name[0])) name = "'" + name;
            csv.AppendLine($"\"{name}\";{row.Count};{row.Kg.ToString("0.###", System.Globalization.CultureInfo.GetCultureInfo("bg-BG"))}");
        }
        return File(Encoding.UTF8.GetBytes("\uFEFF" + csv), "text/csv; charset=utf-8", "repoint.csv");
    }

    private IActionResult Result(bool ok, string success)
    {
        TempData["Notice"] = ok ? success : "Промяната не е записана. Провери данните и опитай отново.";
        return RedirectToAction(nameof(Index));
    }
}
