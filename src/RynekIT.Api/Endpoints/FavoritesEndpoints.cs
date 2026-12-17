using RynekIT.Application.Favorites.AddFavorite;
using RynekIT.Application.Favorites.GetFavoriteIds;
using RynekIT.Application.Favorites.GetFavorites;
using RynekIT.Application.Favorites.RemoveFavorite;

namespace RynekIT.Api.Endpoints;

public static class FavoritesEndpoints
{
    public static IEndpointRouteBuilder MapFavoritesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/favorites").WithTags("Favorites").RequireAuthorization();

        group.MapGet("/", GetFavorites).WithName("GetFavorites");
        group.MapGet("/ids", GetFavoriteIds).WithName("GetFavoriteIds");
        group.MapPut("/{offerId:int}", AddFavorite).WithName("AddFavorite");
        group.MapDelete("/{offerId:int}", RemoveFavorite).WithName("RemoveFavorite");

        return app;
    }

    private static async Task<IResult> GetFavorites(GetFavoritesHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(cancellationToken);

        return TypedResults.Ok(result);
    }

    private static async Task<IResult> GetFavoriteIds(GetFavoriteIdsHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(cancellationToken);

        return TypedResults.Ok(result);
    }

    private static async Task<IResult> AddFavorite(int offerId, AddFavoriteHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(offerId, cancellationToken);

        return result == AddFavoriteResult.OfferNotFound
            ? TypedResults.Problem("Nie ma takiej oferty.", statusCode: StatusCodes.Status404NotFound)
            : TypedResults.NoContent();
    }

    private static async Task<IResult> RemoveFavorite(int offerId, RemoveFavoriteHandler handler, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(offerId, cancellationToken);

        return TypedResults.NoContent();
    }
}
