using RynekIT.Application.Analytics.GetSkillDemand;
using RynekIT.Domain.Offers;
using RynekIT.Domain.Skills;

namespace RynekIT.Application.UnitTests.Analytics;

public class GetSkillDemandHandlerTests
{
    private static async Task<TestDbContext> CreateDbAsync()
    {
        var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };

        var python = new Skill { Name = "python", Category = SkillCategory.Technology };
        var java = new Skill { Name = "java", Category = SkillCategory.Technology };
        var medical = new Skill { Name = "medical", Category = SkillCategory.Other };
        var react = new Skill { Name = "react", Category = SkillCategory.Technology };
        var dev = new Skill { Name = "dev", Category = SkillCategory.Role };
        var senior = new Skill { Name = "senior", Category = SkillCategory.Level };

        db.Offers.AddRange(
            CreateOffer(company, "1", python, java, medical, dev, senior),
            CreateOffer(company, "2", python, java, medical, dev, senior),
            CreateOffer(company, "3", python, react, dev, senior),
            CreateOffer(company, "4", medical, dev, senior));

        await db.SaveChangesAsync();
        return db;
    }

    private static Offer CreateOffer(Company company, string id, params Skill[] skills)
    {
        var offer = new Offer
        {
            Company = company,
            Title = "Developer",
            Source = "test",
            SourceOfferId = id,
            SourceUrl = "https://example.com",
        };

        foreach (var skill in skills)
        {
            offer.OfferSkills.Add(new OfferSkill { Offer = offer, Skill = skill });
        }

        return offer;
    }

    [Fact]
    public async Task ReturnsSkillsByOfferCountWithShareOfAllOffers()
    {
        await using var db = await CreateDbAsync();

        var result = await new GetSkillDemandHandler(db).HandleAsync(new GetSkillDemandQuery(), CancellationToken.None);

        Assert.Equal(
            [new SkillDemand("python", 3, 0.75), new SkillDemand("java", 2, 0.5), new SkillDemand("react", 1, 0.25)],
            result);
    }

    [Fact]
    public async Task CountsOnlyTechnologies()
    {
        await using var db = await CreateDbAsync();

        var result = await new GetSkillDemandHandler(db).HandleAsync(new GetSkillDemandQuery(), CancellationToken.None);

        Assert.DoesNotContain(result, s => s.Skill is "dev" or "senior" or "medical");
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    public async Task Top_LimitsNumberOfSkills(int top, int expectedCount)
    {
        await using var db = await CreateDbAsync();

        var result = await new GetSkillDemandHandler(db).HandleAsync(new GetSkillDemandQuery(top), CancellationToken.None);

        Assert.Equal(expectedCount, result.Count);
    }

    [Fact]
    public async Task SameOfferCount_OrdersByName()
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };
        db.Offers.AddRange(
            CreateOffer(company, "1", new Skill { Name = "sql", Category = SkillCategory.Technology }),
            CreateOffer(company, "2", new Skill { Name = "docker", Category = SkillCategory.Technology }));
        await db.SaveChangesAsync();

        var result = await new GetSkillDemandHandler(db).HandleAsync(new GetSkillDemandQuery(), CancellationToken.None);

        Assert.Equal(["docker", "sql"], result.Select(s => s.Skill));
    }

    [Fact]
    public async Task OffersWithoutTechnologies_ReturnsEmptyList()
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };
        db.Offers.Add(CreateOffer(company, "1", new Skill { Name = "medical", Category = SkillCategory.Other }));
        await db.SaveChangesAsync();

        var result = await new GetSkillDemandHandler(db).HandleAsync(new GetSkillDemandQuery(), CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task EmptyDatabase_ReturnsEmptyList()
    {
        await using var db = TestDbContext.Create();

        var result = await new GetSkillDemandHandler(db).HandleAsync(new GetSkillDemandQuery(), CancellationToken.None);

        Assert.Empty(result);
    }
}
