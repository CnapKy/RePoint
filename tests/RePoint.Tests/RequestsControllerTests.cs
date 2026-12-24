using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RePoint.Services;
using RePoint.Web.Controllers;
using RePoint.Web.ViewModels;
using Xunit;

namespace RePoint.Tests;

public sealed class RequestsControllerTests
{
    private readonly HandoverRepositoryStub repository = new() { MaterialAvailable = true };

    private RequestsController CreateController()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "owner")], "Test"));
        return new RequestsController(new HandoverService(repository, new HandoverPolicy()))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 0)]
    public async Task PrefillsOnlyAnAcceptedMaterial(int material, int expected)
    {
        var result = await CreateController().Create(1, material, CancellationToken.None);
        var model = Assert.IsType<HandoverCreateViewModel>(Assert.IsType<ViewResult>(result).Model);

        Assert.Equal(1, model.CollectionPointId);
        Assert.Equal(expected, model.MaterialId);
    }

    [Fact]
    public async Task RefreshPreservesTypedWeightAndNeverWritesEvenWithACompleteForm()
    {
        var controller = CreateController();
        var input = new HandoverCreateViewModel { CollectionPointId = 2, MaterialId = 3, EstimatedKg = 2.5m };
        controller.ModelState.SetModelValue("EstimatedKg", "2,50", "2,50");
        controller.ModelState.SetModelValue("MaterialId", "3", "3");

        var result = await controller.Create(input, refreshMaterials: true, CancellationToken.None);
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<HandoverCreateViewModel>(view.Model);

        Assert.Null(repository.SubmittedRequest);
        Assert.Equal("2,50", view.ViewData.ModelState["EstimatedKg"]?.AttemptedValue);
        Assert.False(view.ViewData.ModelState.ContainsKey("MaterialId"));
        Assert.Equal(0, model.MaterialId);
        Assert.Equal("3", Assert.Single(model.Materials).Value);
    }

    [Fact]
    public async Task RefreshRejectsInactivePointWithoutValidatingUnfinishedFields()
    {
        var controller = CreateController();
        controller.ModelState.AddModelError("EstimatedKg", "Въведи количество.");
        controller.ModelState.AddModelError("MaterialId", "Избери материал.");

        var result = await controller.Create(new HandoverCreateViewModel { CollectionPointId = 42 },
            refreshMaterials: true, CancellationToken.None);

        Assert.IsType<ViewResult>(result);
        Assert.Null(repository.SubmittedRequest);
        Assert.Equal("Избери активен пункт.", Assert.Single(controller.ModelState.Values.SelectMany(v => v.Errors)).ErrorMessage);
    }
}
