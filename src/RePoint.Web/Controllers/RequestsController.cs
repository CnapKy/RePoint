using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RePoint.Services;
using RePoint.Web.ViewModels;

namespace RePoint.Web.Controllers;

[Authorize]
public class RequestsController(HandoverService handovers) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int pageNumber, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return Challenge();

        var history = await handovers.GetHistoryAsync(userId, pageNumber, ct);
        return View(new MyRequestsViewModel
        {
            Requests = history.Requests,
            Page = history.Page,
            TotalPages = history.TotalPages,
            TotalCount = history.TotalCount
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? pointId, int? materialId, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        var model = new HandoverCreateViewModel { CollectionPointId = pointId.GetValueOrDefault() };
        await LoadOptionsAsync(model, ct);

        if (pointId.HasValue && !model.Points.Any(option => option.Value == FormatId(pointId.Value)))
            return NotFound();

        if (materialId.HasValue && model.Materials.Any(option => option.Value == FormatId(materialId.Value)))
            model.MaterialId = materialId.Value;

        return View(model);
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Materials(int pointId, CancellationToken ct)
    {
        if (pointId < 1 || !ModelState.IsValid)
            return BadRequest();

        var options = await handovers.GetMaterialsAsync(pointId, ct);
        return Json(options.Select(option => new { Value = FormatId(option.Id), Text = option.Name }));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HandoverCreateViewModel model, [FromForm] bool refreshMaterials, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return Challenge();

        if (refreshMaterials)
        {
            // Changing the point without JavaScript must never submit a handover.
            ModelState.Remove(nameof(model.MaterialId));
            ModelState.ClearValidationState(nameof(model.EstimatedKg));
            model.MaterialId = 0;
            await LoadOptionsAsync(model, ct);
            if (!model.Points.Any(p => p.Value == FormatId(model.CollectionPointId)))
            {
                ModelState.Remove(nameof(model.CollectionPointId));
                ModelState.AddModelError(nameof(model.CollectionPointId), "Избери активен пункт.");
            }

            return View(model);
        }

        if (ModelState.IsValid)
        {
            var result = await handovers.SubmitAsync(userId, model.CollectionPointId, model.MaterialId, model.EstimatedKg, ct, model.SubmissionId, model.Note);
            switch (result)
            {
                case SubmitHandoverResult.Submitted:
                    TempData["Notice"] = "Заявката е подадена успешно.";
                    return RedirectToAction(nameof(Index));
                case SubmitHandoverResult.InvalidEstimate:
                    ModelState.AddModelError(nameof(model.EstimatedKg),
                        "Въведи количество с най-много три знака след десетичния разделител.");
                    break;
                case SubmitHandoverResult.MaterialUnavailable:
                    ModelState.AddModelError(nameof(model.MaterialId), "Избраният пункт не приема този материал.");
                    break;
            }
        }

        await LoadOptionsAsync(model, ct);
        return View(model);
    }

    private async Task LoadOptionsAsync(HandoverCreateViewModel model, CancellationToken ct)
    {
        var points = await handovers.GetPointsAsync(ct);
        model.Points = points.Select(point => new SelectListItem(point.Name, FormatId(point.Id))).ToArray();
        if (model.CollectionPointId > 0)
        {
            var materials = await handovers.GetMaterialsAsync(model.CollectionPointId, ct);
            model.Materials = materials.Select(material => new SelectListItem(material.Name, FormatId(material.Id))).ToArray();
        }
    }

    private static string FormatId(int id) => id.ToString(CultureInfo.InvariantCulture);
}
