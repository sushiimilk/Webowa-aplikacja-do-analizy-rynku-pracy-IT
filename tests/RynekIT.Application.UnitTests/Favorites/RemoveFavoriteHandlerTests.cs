using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Favorites.RemoveFavorite;
using static RynekIT.Application.UnitTests.Favorites.FavoritesTestData;

namespace RynekIT.Application.UnitTests.Favorites;

public class RemoveFavoriteHandlerTests
{
    private static readonly DateTime CreatedAt = new(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task RemovesOnlyCurrentUsersFavorite()
    {
        await using var db = await CreateDbAsync();
        await AddFavoriteAsync(db, UserId, 2, CreatedAt);
        await AddFavoriteAsync(db, OtherUserId, 2, CreatedAt);

        await new RemoveFavoriteHandler(db, new FakeCurrentUser(UserId)).HandleAsync(2, CancellationToken.None);

        var remaining = await db.FavoriteOffers.SingleAsync();
        Assert.Equal(OtherUserId, remaining.UserId);
    }

    [Fact]
    public async Task OfferNotInFavorites_DoesNothing()
    {
        await using var db = await CreateDbAsync();
        await AddFavoriteAsync(db, UserId, 1, CreatedAt);

        await new RemoveFavoriteHandler(db, new FakeCurrentUser(UserId)).HandleAsync(2, CancellationToken.None);

        Assert.Equal(1, await db.FavoriteOffers.CountAsync());
    }
}
