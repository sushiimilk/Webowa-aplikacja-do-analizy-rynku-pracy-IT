using RynekIT.Application.Analytics.GetMarketSummary;
using RynekIT.Application.Analytics.GetSalaryStatsByContract;
using RynekIT.Domain.Offers;
using RynekIT.Domain.Skills;

namespace RynekIT.Application.UnitTests.Analytics;

public class TechnologyFilterTests
{
    private static Offer CreateOffer(string id, Skill skill, WorkMode workMode, params OfferSalary[] salaries) => new()
    {
        Company = new Company { Name = "DataForge " + id },
        Title = "Developer",
        WorkMode = workMode,
        Source = "test",
        SourceOfferId = id,
        SourceUrl = "https://example.com",
        SalaryMinNormalized = salaries.FirstOrDefault(s => s.EmploymentType == EmploymentType.Permanent)?.SalaryMinNormalized,
        SalaryMaxNormalized = salaries.FirstOrDefault(s => s.EmploymentType == EmploymentType.Permanent)?.SalaryMaxNormalized,
        OfferSkills = [new OfferSkill { Skill = skill }],
        Salaries = salaries,
    };

    private static OfferSalary Salary(EmploymentType? type, decimal? min, decimal? max) => new()
    {
        EmploymentType = type,
        SalaryMinNormalized = min,
        SalaryMaxNormalized = max,
    };

    private static async Task<TestDbContext> CreateDbAsync()
    {
        var java = new Skill { Name = "java", Category = SkillCategory.Technology };
        var python = new Skill { Name = "python", Category = SkillCategory.Technology };
        var agile = new Skill { Name = "agile", Category = SkillCategory.Other };

        var db = TestDbContext.Create();
        db.Offers.AddRange(
            CreateOffer("1", java, WorkMode.Remote,
                Salary(EmploymentType.Permanent, 8_000, 12_000),
                Salary(EmploymentType.B2B, 20_000, 20_000)),
            CreateOffer("2", java, WorkMode.Hybrid, Salary(EmploymentType.Permanent, 20_000, null)),
            CreateOffer("3", java, WorkMode.Onsite, Salary(EmploymentType.Permanent, null, 30_000)),
            CreateOffer("4", java, WorkMode.Remote, Salary(EmploymentType.Permanent, 40_000, 40_000)),
            CreateOffer("5", java, WorkMode.Onsite,
                Salary(null, 90_000, 90_000),
                Salary(EmploymentType.Mandate, 5_000, 5_000),
                Salary(EmploymentType.B2B, null, null)),
            CreateOffer("6", python, WorkMode.Remote, Salary(EmploymentType.Permanent, 99_000, 99_000)),
            CreateOffer("7", agile, WorkMode.Remote, Salary(EmploymentType.Permanent, 99_000, 99_000)));
        await db.SaveChangesAsync();
        return db;
    }

    private static async Task<IReadOnlyList<ContractSalaryStats>> GetStatsAsync(string? skill)
    {
        await using var db = await CreateDbAsync();
        return await new GetSalaryStatsByContractHandler(db)
            .HandleAsync(new GetSalaryStatsByContractQuery(skill), CancellationToken.None);
    }

    private static async Task<MarketSummary> GetSummaryAsync(string? skill)
    {
        await using var db = await CreateDbAsync();
        return await new GetMarketSummaryHandler(db)
            .HandleAsync(new GetMarketSummaryQuery(skill), CancellationToken.None);
    }

    [Theory]
    [InlineData("java")]
    [InlineData("  Java ")]
    public async Task Summary_CountsOnlyOffersWithTechnology(string skill)
    {
        var result = await GetSummaryAsync(skill);

        Assert.Equal(5, result.OfferCount);
        Assert.Equal(0.4, result.RemoteShare);
        Assert.Equal(25_000, result.MedianSalary);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public async Task Summary_WithoutSkill_CountsAllOffers(string? skill)
    {
        Assert.Equal(7, (await GetSummaryAsync(skill)).OfferCount);
    }

    [Theory]
    [InlineData("nieznana")]
    [InlineData("agile")]
    public async Task UnknownOrNonTechnologySkill_ReturnsEmptyStats(string skill)
    {
        var summary = await GetSummaryAsync(skill);
        var stats = await GetStatsAsync(skill);

        Assert.Equal(0, summary.OfferCount);
        Assert.Null(summary.MedianSalary);
        Assert.Equal([EmploymentType.Permanent, EmploymentType.B2B], stats.Select(s => s.EmploymentType));
        Assert.All(stats, s =>
        {
            Assert.Equal(0, s.OfferCount);
            Assert.Null(s.MedianSalary);
        });
    }

    [Fact]
    public async Task Stats_InterpolateQuartilesForTechnology()
    {
        var uop = (await GetStatsAsync("java"))[0];

        Assert.Equal(4, uop.OfferCount);
        Assert.Equal(17_500, uop.LowerQuartileSalary);
        Assert.Equal(25_000, uop.MedianSalary);
        Assert.Equal(32_500, uop.UpperQuartileSalary);
        Assert.Equal("PLN", uop.SalaryCurrency);
    }

    [Fact]
    public async Task Stats_KeepB2BSeparateAndSkipEmptyAmounts()
    {
        var b2b = (await GetStatsAsync("java"))[1];

        Assert.Equal(EmploymentType.B2B, b2b.EmploymentType);
        Assert.Equal(1, b2b.OfferCount);
        Assert.Equal(20_000, b2b.LowerQuartileSalary);
        Assert.Equal(20_000, b2b.MedianSalary);
        Assert.Equal(20_000, b2b.UpperQuartileSalary);
    }
}
