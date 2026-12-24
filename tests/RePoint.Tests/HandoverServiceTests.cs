using RePoint.Data;
using RePoint.Data.Entities;
using RePoint.Services;
using Xunit;

namespace RePoint.Tests;

public sealed class HandoverServiceTests
{
    [Theory]
    [InlineData("-1")]
    [InlineData("500.001")]
    [InlineData("1.2345")]
    public async Task SubmitRejectsInvalidWeightBeforeWriting(string kilograms)
    {
        var repository = new HandoverRepositoryStub();
        var service = new HandoverService(repository, new HandoverPolicy());

        var result = await service.SubmitAsync("owner", 1, 2,
            decimal.Parse(kilograms, System.Globalization.CultureInfo.InvariantCulture), CancellationToken.None);

        Assert.Equal(SubmitHandoverResult.InvalidEstimate, result);
        Assert.Null(repository.SubmittedRequest);
    }

    [Theory]
    [InlineData(true, SubmitHandoverResult.Submitted)]
    [InlineData(false, SubmitHandoverResult.MaterialUnavailable)]
    public async Task SubmitMapsTheAtomicWriteResult(bool available, SubmitHandoverResult expected)
    {
        var repository = new HandoverRepositoryStub { MaterialAvailable = available };
        var service = new HandoverService(repository, new HandoverPolicy());

        var result = await service.SubmitAsync("owner", 1, 2, 1.234m, CancellationToken.None);

        Assert.Equal(expected, result);
        Assert.NotNull(repository.SubmittedRequest);
        Assert.Equal("owner", repository.SubmittedRequest.UserId);
        Assert.Equal(1, repository.SubmittedRequest.CollectionPointId);
        Assert.Equal(2, repository.SubmittedRequest.MaterialId);
        Assert.Equal(1.234m, repository.SubmittedRequest.EstimatedKg);
        Assert.Equal(HandoverStatus.Submitted, repository.SubmittedRequest.Status);
    }

    [Theory]
    [InlineData(0, 9, 1, 1, 0)]
    [InlineData(12, -1, 1, 1, 0)]
    [InlineData(13, 9, 2, 2, 12)]
    public async Task HistoryBoundsThePageAndPassesTheOwnerToBothQueries(
        int count, int requestedPage, int page, int totalPages, int offset)
    {
        var repository = new HandoverRepositoryStub { Count = count };
        var service = new HandoverService(repository, new HandoverPolicy());

        var history = await service.GetHistoryAsync("owner", requestedPage, CancellationToken.None);

        Assert.Equal("owner", repository.CountUserId);
        Assert.Equal(("owner", offset, 12), repository.ListCall);
        Assert.Equal((page, totalPages, count), (history.Page, history.TotalPages, history.TotalCount));
    }
}
