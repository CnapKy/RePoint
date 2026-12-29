using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using RePoint.Services;
using RePoint.Web.ViewModels;

namespace RePoint.Web.Controllers;

public class PointsController(ICatalogService catalog) : Controller
{
    public async Task<IActionResult> Index(string? city, int? materialId, CancellationToken ct)
    {
        var materials = await catalog.GetMaterialCatalogAsync(ct);
        var model = new PointSearchViewModel
        {
            City = city?.Trim(),
            MaterialId = materialId,
            Cities = await catalog.GetActiveCitiesAsync(ct),
            Suggestions = await catalog.SuggestionsAsync(ct),
            Materials = materials
        };

        if (model.City?.Length > PointSearchViewModel.CityMaxLength)
            model.CityError = $"Въведи град с до {PointSearchViewModel.CityMaxLength} знака.";

        if (ModelState.GetFieldValidationState(nameof(materialId)) == ModelValidationState.Invalid ||
            (materialId.HasValue && materials.All(material => material.Id != materialId)))
            model.MaterialError = "Избери материал от списъка.";

        if (!model.HasErrors)
            model.Points = await catalog.SearchPointsAsync(model.City, materialId, ct);

        return View(model);
    }

    public async Task<IActionResult> Details(int id, string? city, int? materialId, CancellationToken ct)
    {
        var point = await catalog.GetPointAsync(id, ct);
        if (point == null) return NotFound();
        return View(new PointDetailsViewModel(point, city, materialId)
        {
            Nearby = await catalog.NearbyAsync(point, materialId, ct)
        });
    }
}
