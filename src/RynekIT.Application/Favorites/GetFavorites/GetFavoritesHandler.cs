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
            .Select(f => new OfferListItem(
                f.Offer.Id,
                f.Offer.Title,
                f.Offer.Company.Name,
                f.Offer.Location,
                f.Offer.WorkMode,
                f.Offer.SalaryMin,
                f.Offer.SalaryMax,
                f.Offer.SalaryCurrency,
                f.Offer.Source,
                f.Offer.SourceUrl,
                f.Offer.PublishedAt))
            .ToListAsync(cancellationToken);
    }
}
