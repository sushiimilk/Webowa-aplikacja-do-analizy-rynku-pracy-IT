using RynekIT.Application.Analytics.GetSalaryStatsByContract;
using RynekIT.Domain.Offers;

namespace RynekIT.Application.UnitTests.Analytics;

public class GetSalaryStatsByContractHandlerTests
{
    private static async Task<IReadOnlyList<ContractSalaryStats>> GetStatsAsync(params SalaryStatsByContract[] rows)
    {
        await using var db = TestDbContext.Create();

        db.SalaryStatsByContract.AddRange(rows);
        await db.SaveChangesAsync();

        return await new GetSalaryStatsByContractHandler(db).HandleAsync(new GetSalaryStatsByContractQuery(), CancellationToken.None);
    }

    private static SalaryStatsByContract Row(
        EmploymentType type,
        int offerCount,
        decimal? lower,
        decimal? median,
        decimal? upper) => new()
    {
        EmploymentType = type,
        OfferCount = offerCount,
        LowerQuartileSalary = lower,
        MedianSalary = median,
        UpperQuartileSalary = upper,
        SalaryCurrency = "PLN",
    };

    [Fact]
    public async Task ReturnsUopFirstThenB2B()
    {
        var result = await GetStatsAsync(
            Row(EmploymentType.B2B, 40, 18_000, 24_000, 30_000),
            Row(EmploymentType.Permanent, 25, 12_000, 15_500, 19_000));

        Assert.Equal([EmploymentType.Permanent, EmploymentType.B2B], result.Select(r => r.EmploymentType));
    }

    [Fact]
    public async Task MapsViewColumns()
    {
        var result = await GetStatsAsync(
            Row(EmploymentType.Permanent, 25, 12_000, 15_500, 19_000),
            Row(EmploymentType.B2B, 40, 18_000, 24_000, 30_000));

        var b2b = result.Single(r => r.EmploymentType == EmploymentType.B2B);
        Assert.Equal(40, b2b.OfferCount);
        Assert.Equal(18_000, b2b.LowerQuartileSalary);
        Assert.Equal(24_000, b2b.MedianSalary);
        Assert.Equal(30_000, b2b.UpperQuartileSalary);
        Assert.Equal("PLN", b2b.SalaryCurrency);
    }

    [Fact]
    public async Task ContractTypeWithoutSalaries_ReturnsZeroCountAndNullAmounts()
    {
        var result = await GetStatsAsync(
            Row(EmploymentType.Permanent, 25, 12_000, 15_500, 19_000),
            Row(EmploymentType.B2B, 0, null, null, null));

        var b2b = result.Single(r => r.EmploymentType == EmploymentType.B2B);
        Assert.Equal(0, b2b.OfferCount);
        Assert.Null(b2b.LowerQuartileSalary);
        Assert.Null(b2b.MedianSalary);
        Assert.Null(b2b.UpperQuartileSalary);
    }

    [Fact]
    public async Task MissingRow_IsFilledWithEmptyStats()
    {
        var result = await GetStatsAsync();

        Assert.Equal(2, result.Count);
        Assert.All(result, r =>
        {
            Assert.Equal(0, r.OfferCount);
            Assert.Null(r.MedianSalary);
            Assert.Equal("PLN", r.SalaryCurrency);
        });
    }

    [Fact]
    public async Task OtherContractTypes_AreNotReturned()
    {
        var result = await GetStatsAsync(
            Row(EmploymentType.Permanent, 25, 12_000, 15_500, 19_000),
            Row(EmploymentType.B2B, 40, 18_000, 24_000, 30_000),
            Row(EmploymentType.Mandate, 5, 6_000, 7_000, 8_000));

        Assert.DoesNotContain(result, r => r.EmploymentType == EmploymentType.Mandate);
    }
}
