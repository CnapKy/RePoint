using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace RePoint.Web.ViewModels;

public class HandoverCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Избери пункт.")]
    public int CollectionPointId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Избери материал.")]
    public int MaterialId { get; set; }

    [ModelBinder(BinderType = typeof(EstimatedWeightModelBinder))]
    [Range(typeof(decimal), "0.001", "500", ErrorMessage = "Количеството трябва да е между 0,001 и 500 кг.")]
    public decimal EstimatedKg { get; set; }

    public Guid SubmissionId { get; set; } = Guid.NewGuid();

    [StringLength(350, ErrorMessage = "Бележката може да е до 350 знака.")]
    public string? Note { get; set; }

    [BindNever]
    public IReadOnlyList<SelectListItem> Points { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SelectListItem> Materials { get; set; } = [];
}
