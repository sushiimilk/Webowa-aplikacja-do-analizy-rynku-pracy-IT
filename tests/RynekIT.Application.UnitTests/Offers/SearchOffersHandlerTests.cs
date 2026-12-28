using RynekIT.Application.Offers.SearchOffers;
using RynekIT.Domain.Offers;

namespace RynekIT.Application.UnitTests.Offers;

public class SearchOffersHandlerTests
{
    private static async Task<TestDbContext> CreateDbWithOffersAsync()
    {
        var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };

        db.Offers.AddRange(
            CreateOffer(company, "Junior Python Developer", WorkMode.Remote, new DateTime(2026, 11, 1)),
            CreateOffer(company, "Senior .NET Developer", WorkMode.Hybrid, new DateTime(2026, 11, 3)),
            CreateOffer(company, "Data Analyst", WorkMode.Onsite, new DateTime(2026, 11, 2)));

        await db.SaveChangesAsync();
        return db;
    }

    private static Offer CreateOffer(Company company, string title, WorkMode workMode, DateTime publishedAt) => new()
    {
        Company = company,
        Title = title,
        WorkMode = workMode,
        Source = "test",
        SourceOfferId = title,
        SourceUrl = "https://example.com",
        PublishedAt = publishedAt,
    };

    [Fact]
    public async Task WithoutFilters_ReturnsAllOffersNewestFirst()
    {
        await using var db = await CreateDbWithOffersAsync();

        var result = await new SearchOffersHandler(db).HandleAsync(new SearchOffersQuery(), CancellationToken.None);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(["Senior .NET Developer", "Data Analyst", "Junior Python Developer"], result.Items.Select(o => o.Title));
    }

    [Fact]
    public async Task Phrase_FiltersByTitle()
    {
        await using var db = await CreateDbWithOffersAsync();

        var result = await new SearchOffersHandler(db).HandleAsync(new SearchOffersQuery(Phrase: "Developer"), CancellationToken.None);

        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task WorkMode_FiltersByWorkMode()
    {
        await using var db = await CreateDbWithOffersAsync();

        var result = await new SearchOffersHandler(db).HandleAsync(new SearchOffersQuery(WorkMode: WorkMode.Remote), CancellationToken.None);

        var offer = Assert.Single(result.Items);
        Assert.Equal("Junior Python Developer", offer.Title);
    }

    [Fact]
    public async Task Paging_ReturnsRequestedPageAndTotalCount()
    {
        await using var db = await CreateDbWithOffersAsync();

        var result = await new SearchOffersHandler(db).HandleAsync(new SearchOffersQuery(Page: 2, PageSize: 2), CancellationToken.None);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal("Junior Python Developer", Assert.Single(result.Items).Title);
    }

    [Fact]
    public async Task Items_ContainSourceAndSourceUrl()
    {
        await using var db = await CreateDbWithOffersAsync();

        var result = await new SearchOffersHandler(db).HandleAsync(new SearchOffersQuery(), CancellationToken.None);

        Assert.All(result.Items, o =>
        {
            Assert.Equal("test", o.Source);
            Assert.Equal("https://example.com", o.SourceUrl);
        });
    }

    [Fact]
    public async Task PageSize_IsLimitedToMaximum()
    {
        await using var db = await CreateDbWithOffersAsync();

        var result = await new SearchOffersHandler(db).HandleAsync(new SearchOffersQuery(PageSize: 1000), CancellationToken.None);

        Assert.Equal(SearchOffersQuery.MaxPageSize, result.PageSize);
    }

    [Fact]
    public async Task Items_ContainSalariesForEachContractType()
    {
        await using var db = TestDbContext.Create();
        var offer = CreateOffer(new Company { Name = "DataForge" }, "Backend Developer", WorkMode.Remote, new DateTime(2026, 11, 1));
        offer.Salaries.Add(new OfferSalary
        {
            EmploymentType = EmploymentType.Permanent,
            SalaryMin = 15_000,
            SalaryMax = 20_000,
            SalaryCurrency = "PLN",
            SalaryPeriod = SalaryPeriod.Month,
        });
        offer.Salaries.Add(new OfferSalary
        {
            EmploymentType = EmploymentType.B2B,
            SalaryMin = 120,
            SalaryMax = 150,
            SalaryCurrency = "PLN",
            SalaryPeriod = SalaryPeriod.Hour,
        });
        db.Offers.Add(offer);
        await db.SaveChangesAsync();

        var result = await new SearchOffersHandler(db).HandleAsync(new SearchOffersQuery(), CancellationToken.None);

        var item = Assert.Single(result.Items);
        Assert.Equal(
            [
                new OfferSalaryItem(EmploymentType.Permanent, 15_000, 20_000, "PLN", SalaryPeriod.Month),
                new OfferSalaryItem(EmploymentType.B2B, 120, 150, "PLN", SalaryPeriod.Hour),
            ],
            item.Salaries);
    }

    [Theory]
    [InlineData(null, false, new[] { "Brak", "UoP", "B2B bez kwoty", "UoP z kwota i B2B bez" })]
    [InlineData(null, true, new[] { "UoP", "UoP z kwota i B2B bez" })]
    [InlineData(EmploymentType.B2B, false, new[] { "B2B bez kwoty", "UoP z kwota i B2B bez" })]
    [InlineData(EmploymentType.B2B, true, new string[0])]
    [InlineData(EmploymentType.Permanent, true, new[] { "UoP", "UoP z kwota i B2B bez" })]
    public async Task ContractTypeAndSalary_AreCheckedOnTheSameSalary(EmploymentType? type, bool withSalary, string[] expected)
    {
        await using var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };
        Offer Create(string title, params OfferSalary[] salaries)
        {
            var offer = CreateOffer(company, title, WorkMode.Remote, new DateTime(2026, 11, 1));
            offer.Salaries = salaries;
            return offer;
        }

        db.Offers.AddRange(
            Create("Brak"),
            Create("UoP", new OfferSalary { EmploymentType = EmploymentType.Permanent, SalaryMax = 20_000 }),
            Create("B2B bez kwoty", new OfferSalary { EmploymentType = EmploymentType.B2B }),
            Create("UoP z kwota i B2B bez",
                new OfferSalary { EmploymentType = EmploymentType.Permanent, SalaryMin = 15_000 },
                new OfferSalary { EmploymentType = EmploymentType.B2B }));
        await db.SaveChangesAsync();

        var result = await new SearchOffersHandler(db).HandleAsync(
            new SearchOffersQuery(EmploymentType: type, WithSalary: withSalary), CancellationToken.None);

        Assert.Equal(expected.Order(), result.Items.Select(o => o.Title).Order());
        Assert.Equal(expected.Length, result.TotalCount);
    }

    [Fact]
    public async Task OfferWithoutSalaries_HasEmptySalaryList()
    {
        await using var db = await CreateDbWithOffersAsync();

        var result = await new SearchOffersHandler(db).HandleAsync(new SearchOffersQuery(), CancellationToken.None);

        Assert.All(result.Items, o => Assert.Empty(o.Salaries));
    }
}
