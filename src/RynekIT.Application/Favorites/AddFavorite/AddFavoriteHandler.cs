using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Domain.Users;

namespace RynekIT.Application.Favorites.AddFavorite;

public sealed class AddFavoriteHandler(IAppDbContext db, ICurrentUser currentUser, TimeProvider timeProvider)
{
    public async Task<AddFavoriteResult> HandleAsync(int offerId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        if (!await db.Offers.AnyAsync(o => o.Id == offerId, cancellationToken))
        {
            return AddFavoriteResult.OfferNotFound;
        }

        if (await db.FavoriteOffers.AnyAsync(f => f.UserId == userId && f.OfferId == offerId, cancellationToken))
        {
            return AddFavoriteResult.AlreadyFavorite;
        }

        db.FavoriteOffers.Add(new FavoriteOffer
        {
            UserId = userId,
            OfferId = offerId,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync(cancellationToken);

        return AddFavoriteResult.Added;
    }
}
