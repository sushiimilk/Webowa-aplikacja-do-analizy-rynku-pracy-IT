using RynekIT.Application.Abstractions;
using RynekIT.Application.Cvs.AnalyzeCv;
using RynekIT.Application.Offers.SearchOffers;
using RynekIT.Domain.Offers;
using RynekIT.Domain.Skills;

namespace RynekIT.Application.UnitTests.Cvs;

public class AnalyzeCvHandlerTests
{
    private sealed class FakeCvTextReader(string text) : ICvTextReader
    {
        public Task<string> ReadTextAsync(Stream content, string fileName, CancellationToken cancellationToken) =>
            Task.FromResult(text);
    }

    private static async Task<TestDbContext> CreateDbAsync()
    {
        var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };

        var python = new Skill { Name = "python", Category = SkillCategory.Technology };
        var sql = new Skill { Name = "sql", Category = SkillCategory.Technology };
        var docker = new Skill { Name = "docker", Category = SkillCategory.Technology };
        var node = new Skill { Name = "node", Category = SkillCategory.Technology };
        var senior = new Skill { Name = "senior", Category = SkillCategory.Level };

        db.SkillAliases.Add(new SkillAlias { Alias = "node.js", Skill = node });
        db.Offers.AddRange(
            CreateOffer(company, 1, "Python Developer", python, sql, senior),
            CreateOffer(company, 2, "Data Engineer", python, sql, docker, node),
            CreateOffer(company, 3, "DevOps", docker),
            CreateOffer(company, 4, "Node Developer", node));

        await db.SaveChangesAsync();
        return db;
    }

    private static Offer CreateOffer(Company company, int id, string title, params Skill[] skills)
    {
        var offer = new Offer
        {
            Id = id,
            Company = company,
            Title = title,
            Source = "test",
            SourceOfferId = id.ToString(),
            SourceUrl = $"https://example.com/{id}",
        };

        foreach (var skill in skills)
        {
            offer.OfferSkills.Add(new OfferSkill { Offer = offer, Skill = skill });
        }

        return offer;
    }

    private static async Task<CvAnalysis> AnalyzeAsync(TestDbContext db, string cvText, Seniority? level = null)
    {
        var handler = new AnalyzeCvHandler(db, new FakeCvTextReader(cvText));
        return await handler.HandleAsync(new AnalyzeCvCommand(Stream.Null, "cv.txt", level), CancellationToken.None);
    }

    [Fact]
    public async Task ReturnsRecognizedTechnologiesSortedByName()
    {
        await using var db = await CreateDbAsync();

        var result = await AnalyzeAsync(db, "Znam SQL, Python i Node.js. Jestem senior.");

        Assert.Equal(["node", "python", "sql"], result.Skills);
    }

    [Fact]
    public async Task RanksOffersByMatchPercent()
    {
        await using var db = await CreateDbAsync();

        var result = await AnalyzeAsync(db, "Python, SQL");

        Assert.Equal([1, 2], result.Matches.Select(m => m.OfferId));

        var best = result.Matches[0];
        Assert.Equal(100, best.MatchPercent);
        Assert.Equal(["python", "sql"], best.MatchedSkills);
        Assert.Empty(best.MissingSkills);

        var second = result.Matches[1];
        Assert.Equal(50, second.MatchPercent);
        Assert.Equal(["docker", "node"], second.MissingSkills);
        Assert.Equal("Data Engineer", second.Title);
        Assert.Equal("DataForge", second.Company);
        Assert.Equal("test", second.Source);
        Assert.Equal("https://example.com/2", second.SourceUrl);
    }

    [Fact]
    public async Task SamePercent_PrefersOfferUsingMoreOfCv()
    {
        await using var db = await CreateDbAsync();

        var result = await AnalyzeAsync(db, "Python, SQL, Docker, Node.js");

        Assert.Equal([2, 1], result.Matches.Select(m => m.OfferId));
    }

    [Fact]
    public async Task BroaderMatch_RanksAboveNarrowOfferWithHigherPercent()
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };
        var python = new Skill { Name = "python", Category = SkillCategory.Technology };
        var sql = new Skill { Name = "sql", Category = SkillCategory.Technology };
        var docker = new Skill { Name = "docker", Category = SkillCategory.Technology };
        var aws = new Skill { Name = "aws", Category = SkillCategory.Technology };
        var go = new Skill { Name = "go", Category = SkillCategory.Technology };
        db.Offers.AddRange(
            CreateOffer(company, 1, "Go Developer", go, docker),
            CreateOffer(company, 2, "Backend Developer", python, sql, docker, aws));
        await db.SaveChangesAsync();

        var result = await AnalyzeAsync(db, "Go, Python, SQL, Docker");

        Assert.Equal([2, 1], result.Matches.Select(m => m.OfferId));
        Assert.Equal([75, 100], result.Matches.Select(m => m.MatchPercent));
    }

    [Fact]
    public async Task NoRecognizedTechnologies_ReturnsNoMatches()
    {
        await using var db = await CreateDbAsync();

        var result = await AnalyzeAsync(db, "Lubię gotować i jeździć na rowerze.");

        Assert.Empty(result.Skills);
        Assert.Empty(result.Matches);
    }

    [Fact]
    public async Task LimitsNumberOfMatches()
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };
        var python = new Skill { Name = "python", Category = SkillCategory.Technology };
        var sql = new Skill { Name = "sql", Category = SkillCategory.Technology };
        db.Offers.AddRange(Enumerable.Range(1, AnalyzeCvCommand.MaxMatches + 5)
            .Select(id => CreateOffer(company, id, $"Python Developer {id}", python, sql)));
        await db.SaveChangesAsync();

        var result = await AnalyzeAsync(db, "Python, SQL");

        Assert.Equal(AnalyzeCvCommand.MaxMatches, result.Matches.Count);
    }

    [Fact]
    public async Task SingleCommonTechnology_IsNotEnough()
    {
        await using var db = await CreateDbAsync();

        var oneSkill = await AnalyzeAsync(db, "Docker");
        var twoSkills = await AnalyzeAsync(db, "Docker, Python");

        Assert.Equal(["docker"], oneSkill.Skills);
        Assert.False(oneSkill.HasEnoughSkills);
        Assert.Empty(oneSkill.Matches);
        Assert.True(twoSkills.HasEnoughSkills);
        Assert.Equal([2], twoSkills.Matches.Select(m => m.OfferId));
    }

    [Fact]
    public async Task RepeatedOffer_IsShownOnceWithBestMatch_AndFreesPlaceForOthers()
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };
        var otherCompany = new Company { Name = "Acme" };
        var python = new Skill { Name = "python", Category = SkillCategory.Technology };
        var sql = new Skill { Name = "sql", Category = SkillCategory.Technology };
        var docker = new Skill { Name = "docker", Category = SkillCategory.Technology };
        db.Offers.AddRange(Enumerable.Range(1, AnalyzeCvCommand.MaxMatches)
            .Select(id => CreateOffer(company, id, "Python Developer", python, sql)));
        db.Offers.AddRange(
            CreateOffer(company, 50, "python developer ", python, sql, docker),
            CreateOffer(otherCompany, 51, "Python Developer", python, sql, docker));
        await db.SaveChangesAsync();

        var result = await AnalyzeAsync(db, "Python, SQL");

        Assert.Equal([AnalyzeCvCommand.MaxMatches, 51], result.Matches.Select(m => m.OfferId));
        Assert.Equal([100, 67], result.Matches.Select(m => m.MatchPercent));
    }

    [Fact]
    public async Task OnePhraseRecognizedAsTwoTechnologies_CountsAsOne()
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };
        var spring = new Skill { Name = "spring", Category = SkillCategory.Technology };
        var springBoot = new Skill { Name = "spring boot", Category = SkillCategory.Technology };
        var java = new Skill { Name = "java", Category = SkillCategory.Technology };
        db.Offers.AddRange(
            CreateOffer(company, 1, "Spring Developer", spring, springBoot),
            CreateOffer(company, 2, "Java Developer", spring, springBoot, java));
        await db.SaveChangesAsync();

        var onlySpring = await AnalyzeAsync(db, "Spring Boot");
        var withJava = await AnalyzeAsync(db, "Spring Boot, Java");

        Assert.Equal(["spring", "spring boot"], onlySpring.Skills);
        Assert.False(onlySpring.HasEnoughSkills);
        Assert.Empty(onlySpring.Matches);
        Assert.Equal([2], withJava.Matches.Select(m => m.OfferId));
    }

    [Fact]
    public async Task Matches_ContainSalariesOfTheirOffer()
    {
        await using var db = await CreateDbAsync();
        db.OfferSalaries.Add(new OfferSalary
        {
            OfferId = 1,
            EmploymentType = EmploymentType.B2B,
            SalaryMin = 20_000,
            SalaryMax = 25_000,
            SalaryCurrency = "PLN",
            SalaryPeriod = SalaryPeriod.Month,
        });
        await db.SaveChangesAsync();

        var result = await AnalyzeAsync(db, "Python, SQL");

        Assert.Equal(
            [new OfferSalaryItem(EmploymentType.B2B, 20_000, 25_000, "PLN", SalaryPeriod.Month)],
            result.Matches[0].Salaries);
        Assert.Empty(result.Matches[1].Salaries);
    }

    [Fact]
    public async Task SameTitleOnDifferentLevels_IsNotRepeated()
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };
        var python = new Skill { Name = "python", Category = SkillCategory.Technology };
        var sql = new Skill { Name = "sql", Category = SkillCategory.Technology };
        var junior = CreateOffer(company, 1, "Python Developer", python, sql);
        var senior = CreateOffer(company, 2, "Python Developer", python, sql);
        junior.Seniority = Seniority.Junior;
        senior.Seniority = Seniority.Senior;
        db.Offers.AddRange(junior, senior);
        await db.SaveChangesAsync();

        var result = await AnalyzeAsync(db, "Python, SQL");

        Assert.Equal([1, 2], result.Matches.Select(m => m.OfferId).Order());
    }

    [Theory]
    [InlineData(null, new[] { 1, 2, 3, 4, 5, 6 })]
    [InlineData(Seniority.Junior, new[] { 1, 2, 3, 6 })]
    [InlineData(Seniority.Mid, new[] { 2, 3, 4, 6 })]
    [InlineData(Seniority.Senior, new[] { 3, 4, 5, 6 })]
    public async Task Level_HidesOffersMoreThanOneLevelAway(Seniority? level, int[] expected)
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };
        var python = new Skill { Name = "python", Category = SkillCategory.Technology };
        var sql = new Skill { Name = "sql", Category = SkillCategory.Technology };
        Seniority?[] levels =
            [Seniority.Intern, Seniority.Junior, Seniority.Mid, Seniority.Senior, Seniority.Lead, null];
        db.Offers.AddRange(levels.Select((seniority, index) =>
        {
            var offer = CreateOffer(company, index + 1, $"Python Developer {index}", python, sql);
            offer.Seniority = seniority;
            return offer;
        }));
        await db.SaveChangesAsync();

        var result = await AnalyzeAsync(db, "Python, SQL", level);

        Assert.Equal(expected, result.Matches.Select(m => m.OfferId).Order());
        Assert.All(result.Matches, m => Assert.Equal(levels[m.OfferId - 1], m.Seniority));
    }
}
