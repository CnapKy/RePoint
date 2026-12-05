using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace RePoint.Web.ViewModels;

public sealed class EstimatedWeightModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, value);
        var normalized = value.FirstValue?.Trim().Replace(',', '.');

        if (decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var kilograms))
        {
            int decimalPoint = normalized!.IndexOf('.');
            if (decimalPoint >= 0 && normalized.Length - decimalPoint - 1 > 3)
            {
                bindingContext.ModelState.TryAddModelError(bindingContext.ModelName,
                    "Въведи количество с най-много три знака след десетичния разделител.");
            }
            else
            {
                bindingContext.Result = ModelBindingResult.Success(kilograms);
            }
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "Въведи количество в килограми.");
        }

        return Task.CompletedTask;
    }
}
