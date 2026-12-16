using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Favorites.AddFavorite;
using static RynekIT.Application.UnitTests.Favorites.FavoritesTestData;

namespace RynekIT.Application.UnitTests.Favorites;

public class AddFavoriteHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static AddFavoriteHandler CreateHandler(TestDbContext db, string? userId = UserId) =>
        new(db, new FakeCurrentUser(userId), new FixedTimeProvider(Now));

    [Fact]
    public async Task NewOffer_IsSavedForCurrentUser()
    {
        await using var db = await CreateDbAsync();

        var result = await CreateHandler(db).HandleAsync(2, CancellationToken.None);

        Assert.Equal(AddFavoriteResult.Added, result);
        var favorite = await db.FavoriteOffers.SingleAsync();
        Assert.Equal(UserId, favorite.UserId);
        Assert.Equal(2, favorite.OfferId);
        Assert.Equal(Now.UtcDateTime, favorite.CreatedAt);
    }

    [Fact]
    public async Task SameOfferTwice_DoesNotCreateDuplicate()
    {
        await using var db = await CreateDbAsync();
        var handler = CreateHandler(db);
        await handler.HandleAsync(2, CancellationToken.None);

        var result = await handler.HandleAsync(2, CancellationToken.None);

        Assert.Equal(AddFavoriteResult.AlreadyFavorite, result);
        Assert.Equal(1, await db.FavoriteOffers.CountAsync());
    }

    [Fact]
    public async Task OfferFavoritedByOtherUser_IsAddedForCurrentUser()
    {
        await using var db = await CreateDbAsync();
        await AddFavoriteAsync(db, OtherUserId, 2, Now.UtcDateTime);

        var result = await CreateHandler(db).HandleAsync(2, CancellationToken.None);

        Assert.Equal(AddFavoriteResult.Added, result);
        Assert.Equal(2, await db.FavoriteOffers.CountAsync());
    }

    [Fact]
    public async Task MissingOffer_ReturnsOfferNotFound()
    {
        await using var db = await CreateDbAsync();

        var result = await CreateHandler(db).HandleAsync(999, CancellationToken.None);

        Assert.Equal(AddFavoriteResult.OfferNotFound, result);
        Assert.Empty(db.FavoriteOffers);
    }

    [Fact]
    public async Task WithoutUser_Throws()
    {
        await using var db = await CreateDbAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateHandler(db, userId: null).HandleAsync(2, CancellationToken.None));
    }
}
