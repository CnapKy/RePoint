using System.Data;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RePoint.Web.Data;
using RePoint.Web.Models;
using RePoint.Web.Services;
using RePoint.Web.ViewModels;

namespace RePoint.Web.Controllers;

[Authorize]
public class RequestsController(ApplicationDbContext db, IHandoverPolicy policy) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int pageNumber, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return Challenge();

        var ownRequests = db.HandoverRequests.AsNoTracking().Where(x => x.UserId == userId);
        var totalCount = await ownRequests.CountAsync(ct);
        var totalPages = Math.Max(1, (totalCount - 1) / MyRequestsViewModel.PageSize + 1);
        var page = Math.Clamp(pageNumber, 1, totalPages);

        var requests = await ownRequests
            .Include(x => x.CollectionPoint)
            .Include(x => x.Material)
            .OrderByDescending(x => x.SubmittedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * MyRequestsViewModel.PageSize)
            .Take(MyRequestsViewModel.PageSize)
            .ToListAsync(ct);

        return View(new MyRequestsViewModel
        {
            Requests = requests,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? pointId, int? materialId, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        var model = new HandoverCreateViewModel { CollectionPointId = pointId.GetValueOrDefault() };
        await LoadOptionsAsync(model, ct);

        if (pointId.HasValue && !model.Points.Any(x => x.Value == FormatId(pointId.Value)))
            return NotFound();

        if (materialId.HasValue && model.Materials.Any(x => x.Value == FormatId(materialId.Value)))
            model.MaterialId = materialId.Value;

        return View(model);
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Materials(int pointId, CancellationToken ct)
    {
        if (pointId < 1 || !ModelState.IsValid)
            return BadRequest();

        var options = await LoadMaterialsAsync(pointId, ct);
        return Json(options.Select(x => new { x.Value, x.Text }));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HandoverCreateViewModel model, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return Challenge();

        if (ModelState.IsValid && !policy.IsValidEstimate(model.EstimatedKg))
            ModelState.AddModelError(nameof(model.EstimatedKg),
                "Въведи количество с най-много три знака след десетичния разделител.");

        if (ModelState.IsValid && await SaveRequestAsync(model, userId, ct))
        {
            TempData["Notice"] = "Заявката е подадена успешно.";
            return RedirectToAction(nameof(Index));
        }

        await LoadOptionsAsync(model, ct);
        return View(model);
    }

    private async Task<bool> SaveRequestAsync(HandoverCreateViewModel model, string userId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (!await AcceptedMaterials(model.CollectionPointId).AnyAsync(x => x.MaterialId == model.MaterialId, ct))
        {
            ModelState.AddModelError(nameof(model.MaterialId), "Избраният пункт не приема този материал.");
            return false;
        }

        db.HandoverRequests.Add(new HandoverRequest
        {
            UserId = userId,
            CollectionPointId = model.CollectionPointId,
            MaterialId = model.MaterialId,
            EstimatedKg = model.EstimatedKg
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private async Task LoadOptionsAsync(HandoverCreateViewModel model, CancellationToken ct)
    {
        var points = await db.CollectionPoints.AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(ct);

        model.Points = points.Select(x => new SelectListItem(x.Name, FormatId(x.Id))).ToArray();
        if (model.CollectionPointId > 0)
            model.Materials = await LoadMaterialsAsync(model.CollectionPointId, ct);
    }

    private IQueryable<PointMaterial> AcceptedMaterials(int pointId)
        => db.PointMaterials.AsNoTracking()
            .Where(x => x.CollectionPointId == pointId && x.IsAccepted && x.CollectionPoint.IsActive);

    private async Task<IReadOnlyList<SelectListItem>> LoadMaterialsAsync(int pointId, CancellationToken ct)
    {
        var materials = await AcceptedMaterials(pointId)
            .OrderBy(x => x.Material.Name)
            .ThenBy(x => x.MaterialId)
            .Select(x => new { x.MaterialId, x.Material.Name })
            .ToListAsync(ct);
        return materials.Select(x => new SelectListItem(x.Name, FormatId(x.MaterialId))).ToArray();
    }

    private static string FormatId(int id) => id.ToString(CultureInfo.InvariantCulture);
}
