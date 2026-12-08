using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using RePoint.Web.Data;
using RePoint.Web.Services;
using RePoint.Web.ViewModels;
namespace RePoint.Web.Controllers;
public class PointsController : Controller
{
    private readonly ICollectionPointService _service;
    private readonly ApplicationDbContext _db;
    public PointsController(ICollectionPointService service, ApplicationDbContext db)
    { _service = service; _db = db; }

    public async Task<IActionResult> Index(string? city, int? materialId, CancellationToken ct)
    {
        var materials = await _db.Materials.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
        var model = new PointSearchViewModel
        {
            City = city?.Trim(),
            MaterialId = materialId,
            Materials = materials
        };

        if (model.City?.Length > PointSearchViewModel.CityMaxLength)
            model.CityError = $"Въведи град с до {PointSearchViewModel.CityMaxLength} знака.";

        if (ModelState.GetFieldValidationState(nameof(materialId)) == ModelValidationState.Invalid ||
            (materialId.HasValue && materials.All(x => x.Id != materialId)))
            model.MaterialError = "Избери материал от списъка.";

        if (!model.HasErrors)
            model.Points = await _service.SearchAsync(model.City, materialId, ct);

        return View(model);
    }

    public async Task<IActionResult> Details(int id, string? city, int? materialId, CancellationToken ct)
    {
        var point = await _db.CollectionPoints.AsNoTracking()
            .Include(x => x.AcceptedMaterials).ThenInclude(x => x.Material)
            .FirstOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
        return point is null ? NotFound() : View(new PointDetailsViewModel(point, city, materialId));
    }
}
