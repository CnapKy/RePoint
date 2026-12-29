using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RePoint.Data.Entities;
using RePoint.Services;
using RePoint.Web.ViewModels;

namespace RePoint.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ManageController(ManagementService service, UserManager<ApplicationUser> users) : Controller
{
    private const string Admin = "Administrator";
    private const string Publishing = Admin + ",Organizer";
    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [Authorize(Roles = Admin), HttpGet]
    public async Task<IActionResult> Index(int days, CancellationToken ct)
        => View(await service.OverviewAsync(days, ct));

    [Authorize(Roles = Admin), HttpPost]
    public async Task<IActionResult> Resolve(int id, CancellationToken ct)
        => Result(await service.ResolveAsync(id, Actor, ct));

    [Authorize(Roles = Admin), HttpPost]
    public async Task<IActionResult> Role(string email, string role, bool? grant, CancellationToken ct)
        => Result(ModelState.IsValid && grant.HasValue && await service.RoleAsync(users, email, role, grant.Value, Actor, ct));

    [Authorize(Roles = Admin), HttpPost]
    public async Task<IActionResult> Material(int id, string name, string? description, CancellationToken ct)
        => Result(ModelState.IsValid && await service.MaterialAsync(id, name, description, Actor, ct));

    [Authorize(Roles = Admin), HttpGet]
    public async Task<IActionResult> Point(int id, CancellationToken ct)
    {
        var p = id == 0 ? new CollectionPoint() : await service.PointAsync(id, ct);
        if (p == null) return NotFound();
        return await Editor(new LocationEdit(p.Id, p.Name, p.City, p.Address, p.OpeningHours, p.Latitude, p.Longitude,
            p.OperatorId, p.AcceptedMaterials.Where(m => m.IsAccepted).Select(m => m.MaterialId).ToArray(), p.IsActive), ct);
    }

    [Authorize(Roles = Admin), HttpPost]
    public async Task<IActionResult> Point(int id, string name, string city, string address, string hours, string? latitude,
        string? longitude, string? operatorId, int[] materials, bool active, CancellationToken ct)
    {
        var edit = new LocationEdit(id, name, city, address, hours, Parse(latitude), Parse(longitude), operatorId, materials, active);
        if (ModelState.IsValid && await service.SavePointAsync(edit, Actor, ct)) return Result(true);
        ModelState.AddModelError("", "Провери полетата, координатите, оператора и материалите. Не прекъсвай прием за чакащи заявки.");
        return await Editor(edit, ct);
    }

    private static decimal? Parse(string? input) => input == null ? null :
        decimal.TryParse(input.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var value) ? value : 999;

    private async Task<IActionResult> Editor(LocationEdit edit, CancellationToken ct)
    {
        ViewBag.Options = await service.MaterialsAsync(ct);
        ViewBag.Operators = await users.GetUsersInRoleAsync("Operator");
        return View("Point", edit);
    }

    [Authorize(Roles = Publishing), HttpGet]
    public async Task<IActionResult> Event(CancellationToken ct)
        => View(await service.PointsAsync(ct));

    [Authorize(Roles = Publishing), HttpPost]
    public async Task<IActionResult> Event(string title, string description, DateTime? start, DateTime? end, int point, CancellationToken ct)
    {
        if (ModelState.IsValid && start.HasValue && end.HasValue && await service.PublishAsync(title, description,
            LocalTime.ToUtc(start.Value), LocalTime.ToUtc(end.Value), point, Actor, ct))
            return RedirectToAction("Index", "Campaigns");
        ModelState.AddModelError("", "Провери пункта и датите. Избери еднозначни часове и бъдещ край. Заглавието и началото не трябва да се повтарят.");
        return await Event(ct);
    }

    [Authorize(Roles = Admin), HttpPost]
    public async Task<IActionResult> Rule(int id, string name, string tags, string tip, int? materialId, CancellationToken ct)
    {
        var ok = ModelState.IsValid && await service.RuleAsync(id, name, tags, tip, materialId, Actor, ct);
        TempData["Notice"] = ok ? "Указанията са записани." : "Провери полетата за липсващи данни или повторено име.";
        return RedirectToAction("Index", "Guide");
    }

    private IActionResult Result(bool ok)
    {
        TempData["Notice"] = ok ? "Промяната е записана." : "Няма промяна. Провери данните и зависимостите.";
        return RedirectToAction(nameof(Index));
    }
}
