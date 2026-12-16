using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;

namespace RynekIT.Application.Favorites.RemoveFavorite;

public sealed class RemoveFavoriteHandler(IAppDbContext db, ICurrentUser currentUser)
{
    public async Task HandleAsync(int offerId, CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        var favorite = await db.FavoriteOffers
            .FirstOrDefaultAsync(f => f.UserId == userId && f.OfferId == offerId, cancellationToken);

        if (favorite is null)
        {
            return;
        }

        db.FavoriteOffers.Remove(favorite);
        await db.SaveChangesAsync(cancellationToken);
    }
}
