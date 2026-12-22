using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Application.Offers.SearchOffers;

namespace RynekIT.Application.Favorites.GetFavorites;

public sealed class GetFavoritesHandler(IAppDbContext db, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<OfferListItem>> HandleAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        return await db.FavoriteOffers
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .ThenByDescending(f => f.OfferId)
            .Select(f => f.Offer)
            .Select(OfferListItem.FromOffer)
            .ToListAsync(cancellationToken);
    }
}
