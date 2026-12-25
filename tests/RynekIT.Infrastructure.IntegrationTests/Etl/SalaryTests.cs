using Microsoft.EntityFrameworkCore;
using RynekIT.Domain.Offers;

namespace RynekIT.Infrastructure.IntegrationTests.Etl;

public sealed class SalaryTests(SqlServerFixture sql) : EtlTestBase(sql)
{
    [Theory]
    [InlineData("PLN", "Month", 10_000, 10_000)]
    [InlineData("PLN", "Hour", 100, 16_800)]
    [InlineData("PLN", "Year", 240_000, 20_000)]
    [InlineData("USD", "Month", 5_000, 20_389.50)]
    [InlineData("EUR", "Month", 4_000, 17_808.80)]
    public async Task Salary_IsConvertedToPlnPerMonth(string currency, string period, decimal amount, decimal expected)
    {
        await ProcessAsync(RawOffers.NoFluffJobs(from: amount, to: amount, currency: currency, period: period));

        var salary = Assert.Single(Assert.Single(await GetOffersAsync()).Salaries);
        Assert.Equal(amount, salary.SalaryMin);
        Assert.Equal(currency, salary.SalaryCurrency);
        Assert.Equal(expected, salary.SalaryMinNormalized);
        Assert.Equal(expected, salary.SalaryMaxNormalized);
    }

    [Theory]
    [InlineData(999, 5_000)]
    [InlineData(150_000, 200_001)]
    public async Task SalaryOutsideRange_IsKeptButNotNormalized(decimal from, decimal to)
    {
        await ProcessAsync(RawOffers.NoFluffJobs(from: from, to: to));

        var offer = Assert.Single(await GetOffersAsync());
        var salary = Assert.Single(offer.Salaries);
        Assert.Equal((from, to), (salary.SalaryMin, salary.SalaryMax));
        Assert.Null(salary.SalaryMinNormalized);
        Assert.Null(salary.SalaryMaxNormalized);
        Assert.Null(offer.SalaryMinNormalized);
        Assert.Null(offer.SalaryMaxNormalized);
    }

    [Theory]
    [InlineData(1_000)]
    [InlineData(200_000)]
    public async Task SalaryAtRangeLimit_IsNormalized(decimal amount)
    {
        await ProcessAsync(RawOffers.NoFluffJobs(from: amount, to: amount));

        Assert.Equal(amount, Assert.Single(Assert.Single(await GetOffersAsync()).Salaries).SalaryMinNormalized);
    }

    [Fact]
    public async Task ReversedRange_IsSwapped()
    {
        await ProcessAsync(RawOffers.NoFluffJobs(from: 20_000, to: 10_000));

        var offer = Assert.Single(await GetOffersAsync());
        var salary = Assert.Single(offer.Salaries);
        Assert.Equal((10_000m, 20_000m), (offer.SalaryMin, offer.SalaryMax));
        Assert.Equal((10_000m, 20_000m), (salary.SalaryMin, salary.SalaryMax));
    }

    [Fact]
    public async Task SolidJobs_UopAndB2B_AreSeparateSalaries()
    {
        await ProcessAsync(RawOffers.SolidJobs(
            salary: new SolidSalary("B2B", 20_000, 28_000),
            secondarySalary: new SolidSalary("UoP", 16_000, 22_000)));

        var offer = Assert.Single(await GetOffersAsync());
        Assert.Equal(2, offer.Salaries.Count);
        Assert.Equal(20_000, offer.Salaries.Single(s => s.EmploymentType == EmploymentType.B2B).SalaryMinNormalized);
        Assert.Equal(16_000, offer.Salaries.Single(s => s.EmploymentType == EmploymentType.Permanent).SalaryMinNormalized);
        // w dbo.Offers pierwszenstwo ma UoP
        Assert.Equal((16_000m, 16_000m), (offer.SalaryMin, offer.SalaryMinNormalized));
    }

    [Theory]
    [InlineData("permanent", EmploymentType.Permanent)]
    [InlineData("b2b", EmploymentType.B2B)]
    [InlineData("zlecenie", EmploymentType.Mandate)]
    [InlineData("intern", EmploymentType.Internship)]
    public async Task NoFluffJobs_ContractTypeIsMapped_AndOnlyUopIsNormalizedInOffers(string type, EmploymentType expected)
    {
        await ProcessAsync(RawOffers.NoFluffJobs(type: type));

        var offer = Assert.Single(await GetOffersAsync());
        var salary = Assert.Single(offer.Salaries);
        Assert.Equal(expected, salary.EmploymentType);
        Assert.Equal(10_000, salary.SalaryMinNormalized);
        Assert.Equal(expected == EmploymentType.Permanent ? 10_000 : null, offer.SalaryMinNormalized);
    }

    [Fact]
    public async Task NoFluffJobs_DailyRate_IsSkipped()
    {
        await ProcessAsync(RawOffers.NoFluffJobs(type: "b2b", from: 1_000, to: 1_200, period: "Day"));

        var offer = Assert.Single(await GetOffersAsync());
        Assert.Empty(offer.Salaries);
        Assert.Null(offer.SalaryMin);
    }

    [Fact]
    public async Task RemoteOk_HasUnknownContractType_AndIsNotNormalizedInOffers()
    {
        await ProcessAsync(RawOffers.RemoteOk(salaryMin: 60_000, salaryMax: 120_000));

        var offer = Assert.Single(await GetOffersAsync());
        var salary = Assert.Single(offer.Salaries);
        Assert.Null(salary.EmploymentType);
        Assert.Equal((20_389.50m, 40_779m), (salary.SalaryMinNormalized, salary.SalaryMaxNormalized));
        Assert.Null(offer.SalaryMinNormalized);
    }

    [Fact]
    public async Task Stats_AreSeparateForUopAndB2B_AndSkipRemoteOk()
    {
        await ProcessAsync(
            RawOffers.NoFluffJobs(id: "UOP1", from: 8_000, to: 12_000),
            RawOffers.NoFluffJobs(id: "UOP2", from: 20_000, to: 20_000),
            RawOffers.NoFluffJobs(id: "B2B1", type: "b2b", from: 30_000, to: 30_000),
            RawOffers.NoFluffJobs(id: "ZLEC", type: "zlecenie", from: 5_000, to: 5_000),
            RawOffers.RemoteOk());

        await using var db = CreateContext();
        var stats = await db.SalaryStatsByContract.AsNoTracking().ToDictionaryAsync(s => s.EmploymentType);

        Assert.Equal(2, stats.Count);
        Assert.Equal((2, 15_000m), (stats[EmploymentType.Permanent].OfferCount, stats[EmploymentType.Permanent].MedianSalary));
        Assert.Equal((1, 30_000m), (stats[EmploymentType.B2B].OfferCount, stats[EmploymentType.B2B].MedianSalary));
    }
}
