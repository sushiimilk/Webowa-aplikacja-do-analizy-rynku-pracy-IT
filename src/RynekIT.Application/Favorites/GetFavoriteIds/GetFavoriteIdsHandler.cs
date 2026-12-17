using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;

namespace RynekIT.Application.Favorites.GetFavoriteIds;

public sealed class GetFavoriteIdsHandler(IAppDbContext db, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<int>> HandleAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        return await db.FavoriteOffers
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderBy(f => f.OfferId)
            .Select(f => f.OfferId)
            .ToListAsync(cancellationToken);
    }
}
