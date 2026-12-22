using RynekIT.Application.Favorites.GetFavoriteIds;
using RynekIT.Application.Favorites.GetFavorites;
using RynekIT.Application.Offers.SearchOffers;
using RynekIT.Domain.Offers;
using static RynekIT.Application.UnitTests.Favorites.FavoritesTestData;

namespace RynekIT.Application.UnitTests.Favorites;

public class GetFavoritesHandlerTests
{
    private static async Task<TestDbContext> CreateDbWithFavoritesAsync()
    {
        var db = await CreateDbAsync();
        await AddFavoriteAsync(db, UserId, 1, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        await AddFavoriteAsync(db, UserId, 3, new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc));
        await AddFavoriteAsync(db, OtherUserId, 2, new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc));
        return db;
    }

    [Fact]
    public async Task ReturnsCurrentUsersOffersNewestFavoriteFirst()
    {
        await using var db = await CreateDbWithFavoritesAsync();

        var result = await new GetFavoritesHandler(db, new FakeCurrentUser(UserId)).HandleAsync(CancellationToken.None);

        Assert.Equal([3, 1], result.Select(o => o.Id));
        var offer = result[0];
        Assert.Equal("Data Analyst", offer.Title);
        Assert.Equal("DataForge", offer.Company);
        Assert.Equal("remoteok", offer.Source);
        Assert.Equal("https://example.com/3", offer.SourceUrl);
    }

    [Fact]
    public async Task FavoriteOffer_ContainsSalaries()
    {
        await using var db = await CreateDbAsync();
        db.OfferSalaries.Add(new OfferSalary
        {
            OfferId = 2,
            EmploymentType = EmploymentType.B2B,
            SalaryMin = 25_000,
            SalaryMax = 30_000,
            SalaryCurrency = "PLN",
            SalaryPeriod = SalaryPeriod.Month,
        });
        await AddFavoriteAsync(db, UserId, 2, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

        var result = await new GetFavoritesHandler(db, new FakeCurrentUser(UserId)).HandleAsync(CancellationToken.None);

        var salary = Assert.Single(Assert.Single(result).Salaries);
        Assert.Equal(new OfferSalaryItem(EmploymentType.B2B, 25_000, 30_000, "PLN", SalaryPeriod.Month), salary);
    }

    [Fact]
    public async Task UserWithoutFavorites_GetsEmptyList()
    {
        await using var db = await CreateDbWithFavoritesAsync();

        var result = await new GetFavoritesHandler(db, new FakeCurrentUser("user-3")).HandleAsync(CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Ids_ReturnsOnlyCurrentUsersOfferIds()
    {
        await using var db = await CreateDbWithFavoritesAsync();

        var result = await new GetFavoriteIdsHandler(db, new FakeCurrentUser(UserId)).HandleAsync(CancellationToken.None);

        Assert.Equal([1, 3], result);
    }
}
