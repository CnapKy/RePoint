using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Primitives;
using RePoint.Web.ViewModels;
using Xunit;

namespace RePoint.Tests;

public class EstimatedWeightModelBinderTests
{
    private const string Field = nameof(HandoverCreateViewModel.EstimatedKg);

    [Theory]
    [InlineData("bg-BG", "12,345", 12345)]
    [InlineData("bg-BG", "12.345", 12345)]
    [InlineData("en-US", "12,345", 12345)]
    [InlineData("en-US", "0.001", 1)]
    public async Task BindModelAsync_HandlesBothDecimalSeparators(string cultureName, string input, int grams)
    {
        var context = CreateContext(cultureName, input);

        await new EstimatedWeightModelBinder().BindModelAsync(context);

        Assert.Equal(0, context.ModelState.ErrorCount);
        Assert.Equal(grams / 1000m, Assert.IsType<decimal>(context.Result.Model));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1,234.56")]
    [InlineData("1e2")]
    [InlineData("+5")]
    [InlineData("1.")]
    [InlineData("3,")]
    [InlineData(",5")]
    [InlineData(".5")]
    [InlineData("-0.5")]
    public async Task BindModelAsync_RejectsMissingOrAmbiguousValues(string? input)
    {
        var context = CreateContext("bg-BG", input);

        await new EstimatedWeightModelBinder().BindModelAsync(context);

        Assert.False(context.Result.IsModelSet);
        Assert.Single(context.ModelState[Field]!.Errors);
    }

    [Theory]
    [InlineData("12,3450")]
    [InlineData("0.0001")]
    public async Task BindModelAsync_RejectsMoreThanThreeFractionalDigits(string input)
    {
        var context = CreateContext("bg-BG", input);

        await new EstimatedWeightModelBinder().BindModelAsync(context);

        Assert.False(context.Result.IsModelSet);
        Assert.Contains("три знака", Assert.Single(context.ModelState[Field]!.Errors).ErrorMessage);
    }

    private static DefaultModelBindingContext CreateContext(string cultureName, string? input)
    {
        var values = new Dictionary<string, StringValues>();
        if (input is not null)
            values.Add(Field, input);

        return new DefaultModelBindingContext
        {
            ModelName = Field,
            ModelMetadata = new EmptyModelMetadataProvider().GetMetadataForType(typeof(decimal)),
            ModelState = new ModelStateDictionary(),
            ValueProvider = new QueryStringValueProvider(
                BindingSource.Query, new Microsoft.AspNetCore.Http.QueryCollection(values),
                CultureInfo.GetCultureInfo(cultureName))
        };
    }
}
