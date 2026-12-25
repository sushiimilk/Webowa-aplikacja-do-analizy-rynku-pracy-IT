using Microsoft.EntityFrameworkCore;
using RynekIT.Domain.Users;
using RynekIT.Infrastructure.Identity;

namespace RynekIT.Infrastructure.IntegrationTests.Etl;

/// <summary>Usuwanie nieaktualnych ofert No Fluff Jobs (warunek zgody NFJ).</summary>
public sealed class ExpirationTests(SqlServerFixture sql) : EtlTestBase(sql)
{
    private static DateTime HoursAgo(int hours) => DateTime.UtcNow.AddHours(-hours);

    [Fact]
    public async Task NoFluffJobsOffer_NotSeenFor72Hours_IsDeletedWithStagingAndFavorites()
    {
        await ProcessAsync(RawOffers.NoFluffJobs(id: "OLD"), RawOffers.NoFluffJobs(id: "FRESH"));
        await AddFavoritesForAllOffersAsync();
        await SetFetchedAtAsync("OLD", HoursAgo(73));

        await RunEtlAsync();

        Assert.Equal("FRESH", Assert.Single(await GetOffersAsync()).SourceOfferId);
        Assert.Equal("FRESH", Assert.Single(await GetRawOffersAsync()).SourceOfferId);
        await using var db = CreateContext();
        Assert.Equal(1, await db.FavoriteOffers.CountAsync());
    }

    [Fact]
    public async Task NoFluffJobsOffer_SeenWithin72Hours_IsKept()
    {
        await ProcessAsync(RawOffers.NoFluffJobs(fetchedAt: HoursAgo(71)));

        Assert.Single(await GetOffersAsync());
    }

    [Fact]
    public async Task NoFluffJobsOffer_MissingFromTwoLastFullRuns_IsDeleted()
    {
        await AddScrapeRunAsync(HoursAgo(10));
        await AddScrapeRunAsync(HoursAgo(5));

        await ProcessAsync(
            RawOffers.NoFluffJobs(id: "GONE", fetchedAt: HoursAgo(20)),
            RawOffers.NoFluffJobs(id: "SEEN", fetchedAt: HoursAgo(9)));

        Assert.Equal("SEEN", Assert.Single(await GetOffersAsync()).SourceOfferId);
    }

    [Fact]
    public async Task IncompleteRuns_DoNotExpireOffers()
    {
        await AddScrapeRunAsync(HoursAgo(10));
        await AddScrapeRunAsync(HoursAgo(5), completed: false);

        await ProcessAsync(RawOffers.NoFluffJobs(fetchedAt: HoursAgo(20)));

        Assert.Single(await GetOffersAsync());
    }

    [Fact]
    public async Task OtherSources_AreKeptAsArchive()
    {
        await ProcessAsync(
            RawOffers.SolidJobs(fetchedAt: HoursAgo(1_000)),
            RawOffers.RemoteOk(fetchedAt: HoursAgo(1_000)));

        Assert.Equal(2, (await GetOffersAsync()).Count);
    }

    private async Task AddFavoritesForAllOffersAsync()
    {
        await using var db = CreateContext();
        var user = new AppUser { UserName = "test@example.com", Email = "test@example.com" };
        db.Users.Add(user);
        foreach (var offerId in await db.Offers.Select(o => o.Id).ToListAsync())
        {
            db.FavoriteOffers.Add(new FavoriteOffer { UserId = user.Id, OfferId = offerId, CreatedAt = DateTime.UtcNow });
        }

        await db.SaveChangesAsync();
    }

    private async Task SetFetchedAtAsync(string sourceOfferId, DateTime fetchedAt)
    {
        await using var db = CreateContext();
        await db.RawOffers.Where(r => r.SourceOfferId == sourceOfferId)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.FetchedAt, fetchedAt));
        await db.Offers.Where(o => o.SourceOfferId == sourceOfferId)
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.FetchedAt, fetchedAt));
    }
}
