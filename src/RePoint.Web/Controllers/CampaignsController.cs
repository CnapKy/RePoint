using Microsoft.AspNetCore.Mvc;
using RePoint.Services;
using RePoint.Web.ViewModels;

namespace RePoint.Web.Controllers;

public class CampaignsController(ICatalogService catalog) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
        => View(new CampaignListViewModel { Campaigns = await catalog.GetCampaignsAsync(ct) });

    public async Task<IActionResult> Calendar(int id, CancellationToken ct)
    {
        var item = (await catalog.GetCampaignsAsync(ct)).SingleOrDefault(c => c.Id == id);
        if (item == null) return NotFound();
        static string Stamp(DateTime utc) => utc.ToString("yyyyMMdd'T'HHmmss'Z'", System.Globalization.CultureInfo.InvariantCulture);
        var title = item.Title.Replace("\\", "\\\\").ReplaceLineEndings(" ").Replace(",", "\\,").Replace(";", "\\;");
        var lines = new[] { "BEGIN:VCALENDAR", "VERSION:2.0", "PRODID:-//RePoint//Campaigns//BG", "BEGIN:VEVENT",
            $"UID:repoint-event-{id}@repoint.local", $"DTSTAMP:{Stamp(DateTime.UtcNow)}", $"DTSTART:{Stamp(item.StartsAtUtc)}",
            $"DTEND:{Stamp(item.EndsAtUtc)}", $"SUMMARY:{title}", "END:VEVENT", "END:VCALENDAR", "" };
        return File(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n", lines)), "text/calendar", $"repoint-{id}.ics");
    }
}
