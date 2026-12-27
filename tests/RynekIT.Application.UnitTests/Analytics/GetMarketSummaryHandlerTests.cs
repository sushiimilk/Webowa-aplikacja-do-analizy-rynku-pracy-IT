using RynekIT.Application.Analytics.GetMarketSummary;
using RynekIT.Domain.Offers;

namespace RynekIT.Application.UnitTests.Analytics;

public class GetMarketSummaryHandlerTests
{
    private static int _nextId;

    private static Offer CreateOffer(
        Company company,
        WorkMode? workMode = WorkMode.Remote,
        decimal? normalizedMin = null,
        decimal? normalizedMax = null,
        decimal? salaryMin = null,
        decimal? salaryMax = null) => new()
    {
        Company = company,
        Title = "Developer",
        WorkMode = workMode,
        Source = "test",
        SourceOfferId = Interlocked.Increment(ref _nextId).ToString(),
        SourceUrl = "https://example.com",
        SalaryMin = salaryMin ?? normalizedMin,
        SalaryMax = salaryMax ?? normalizedMax,
        SalaryMinNormalized = normalizedMin,
        SalaryMaxNormalized = normalizedMax,
    };

    private static async Task<MarketSummary> SummarizeAsync(params Func<Company, Offer>[] offers)
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };

        db.Offers.AddRange(offers.Select(create => create(company)));
        await db.SaveChangesAsync();

        return await new GetMarketSummaryHandler(db).HandleAsync(new GetMarketSummaryQuery(), CancellationToken.None);
    }

    [Fact]
    public async Task EmptyDatabase_ReturnsZerosAndNoMedian()
    {
        var result = await SummarizeAsync();

        Assert.Equal(0, result.OfferCount);
        Assert.Equal(0, result.RemoteShare);
        Assert.Null(result.MedianSalary);
        Assert.Equal("PLN", result.SalaryCurrency);
    }

    [Fact]
    public async Task RemoteShare_IsRemoteOffersDividedByAllOffers()
    {
        var result = await SummarizeAsync(
            c => CreateOffer(c, WorkMode.Remote),
            c => CreateOffer(c, WorkMode.Remote),
            c => CreateOffer(c, WorkMode.Hybrid),
            c => CreateOffer(c, workMode: null));

        Assert.Equal(4, result.OfferCount);
        Assert.Equal(0.5, result.RemoteShare);
    }

    [Fact]
    public async Task MedianSalary_OddCount_ReturnsMiddleOfRangeMidpoints()
    {
        var result = await SummarizeAsync(
            c => CreateOffer(c, normalizedMin: 8_000, normalizedMax: 10_000),
            c => CreateOffer(c, normalizedMin: 16_000, normalizedMax: 20_000),
            c => CreateOffer(c, normalizedMin: 11_000, normalizedMax: 13_000));

        Assert.Equal(12_000, result.MedianSalary);
    }

    [Fact]
    public async Task MedianSalary_EvenCount_AveragesTwoMiddleValues()
    {
        var result = await SummarizeAsync(
            c => CreateOffer(c, normalizedMin: 8_000, normalizedMax: 8_000),
            c => CreateOffer(c, normalizedMin: 12_000, normalizedMax: 12_000),
            c => CreateOffer(c, normalizedMin: 14_000, normalizedMax: 14_000),
            c => CreateOffer(c, normalizedMin: 40_000, normalizedMax: 40_000));

        Assert.Equal(13_000, result.MedianSalary);
    }

    [Fact]
    public async Task MedianSalary_SingleBound_UsesThatBound()
    {
        var result = await SummarizeAsync(
            c => CreateOffer(c, normalizedMin: 9_000),
            c => CreateOffer(c, normalizedMax: 15_000),
            c => CreateOffer(c, normalizedMin: 20_000));

        Assert.Equal(15_000, result.MedianSalary);
    }

    [Fact]
    public async Task MedianSalary_IgnoresOffersWithoutNormalizedSalary()
    {
        var result = await SummarizeAsync(
            c => CreateOffer(c, normalizedMin: 12_000, normalizedMax: 12_000),
            c => CreateOffer(c),
            c => CreateOffer(c, salaryMin: 25_000, salaryMax: 30_000));

        Assert.Equal(3, result.OfferCount);
        Assert.Equal(12_000, result.MedianSalary);
    }
}
