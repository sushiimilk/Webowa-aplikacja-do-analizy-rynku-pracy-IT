using RynekIT.Application.Analytics.GetMarketSummary;
using RynekIT.Domain.Offers;

namespace RynekIT.Application.UnitTests.Analytics;

public class GetMarketSummaryHandlerTests
{
    private static int _nextId;

    private static Offer CreateOffer(
        Company company,
        WorkMode? workMode = WorkMode.Remote,
        decimal? salaryMin = null,
        decimal? salaryMax = null,
        string? currency = "USD",
        SalaryPeriod? period = SalaryPeriod.Year) => new()
    {
        Company = company,
        Title = "Developer",
        WorkMode = workMode,
        Source = "test",
        SourceOfferId = Interlocked.Increment(ref _nextId).ToString(),
        SourceUrl = "https://example.com",
        SalaryMin = salaryMin,
        SalaryMax = salaryMax,
        SalaryCurrency = salaryMin is null && salaryMax is null ? null : currency,
        SalaryPeriod = salaryMin is null && salaryMax is null ? null : period,
    };

    private static async Task<MarketSummary> SummarizeAsync(params Func<Company, Offer>[] offers)
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };

        db.Offers.AddRange(offers.Select(create => create(company)));
        await db.SaveChangesAsync();

        return await new GetMarketSummaryHandler(db).HandleAsync(CancellationToken.None);
    }

    [Fact]
    public async Task EmptyDatabase_ReturnsZerosAndNoMedian()
    {
        var result = await SummarizeAsync();

        Assert.Equal(0, result.OfferCount);
        Assert.Equal(0, result.RemoteShare);
        Assert.Null(result.MedianSalary);
        Assert.Equal("USD", result.SalaryCurrency);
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
            c => CreateOffer(c, salaryMin: 50_000, salaryMax: 70_000),   // 60 000
            c => CreateOffer(c, salaryMin: 90_000, salaryMax: 110_000),  // 100 000
            c => CreateOffer(c, salaryMin: 70_000, salaryMax: 90_000));  // 80 000

        Assert.Equal(80_000, result.MedianSalary);
    }

    [Fact]
    public async Task MedianSalary_EvenCount_AveragesTwoMiddleValues()
    {
        var result = await SummarizeAsync(
            c => CreateOffer(c, salaryMin: 60_000, salaryMax: 60_000),
            c => CreateOffer(c, salaryMin: 80_000, salaryMax: 80_000),
            c => CreateOffer(c, salaryMin: 90_000, salaryMax: 90_000),
            c => CreateOffer(c, salaryMin: 200_000, salaryMax: 200_000));

        Assert.Equal(85_000, result.MedianSalary);
    }

    [Fact]
    public async Task MedianSalary_SingleBound_UsesThatBound()
    {
        var result = await SummarizeAsync(
            c => CreateOffer(c, salaryMin: 70_000),
            c => CreateOffer(c, salaryMax: 90_000),
            c => CreateOffer(c, salaryMin: 100_000));

        Assert.Equal(90_000, result.MedianSalary);
    }

    [Fact]
    public async Task MedianSalary_IgnoresOffersWithoutSalaryOrInOtherCurrencyOrPeriod()
    {
        var result = await SummarizeAsync(
            c => CreateOffer(c, salaryMin: 100_000, salaryMax: 100_000),
            c => CreateOffer(c),
            c => CreateOffer(c, salaryMin: 15_000, salaryMax: 20_000, currency: "PLN"),
            c => CreateOffer(c, salaryMin: 5_000, salaryMax: 6_000, period: SalaryPeriod.Month));

        Assert.Equal(4, result.OfferCount);
        Assert.Equal(100_000, result.MedianSalary);
    }
}
