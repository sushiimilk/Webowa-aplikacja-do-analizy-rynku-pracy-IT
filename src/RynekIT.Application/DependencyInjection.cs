using Microsoft.Extensions.DependencyInjection;
using RynekIT.Application.Analytics.GetMarketSummary;
using RynekIT.Application.Analytics.GetSalaryStatsByContract;
using RynekIT.Application.Analytics.GetSkillDemand;
using RynekIT.Application.Cvs.AnalyzeCv;
using RynekIT.Application.Favorites.AddFavorite;
using RynekIT.Application.Favorites.GetFavoriteIds;
using RynekIT.Application.Favorites.GetFavorites;
using RynekIT.Application.Favorites.RemoveFavorite;
using RynekIT.Application.Offers.SearchOffers;

namespace RynekIT.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<SearchOffersHandler>();
        services.AddScoped<GetMarketSummaryHandler>();
        services.AddScoped<GetSkillDemandHandler>();
        services.AddScoped<GetSalaryStatsByContractHandler>();
        services.AddScoped<AnalyzeCvHandler>();
        services.AddScoped<AddFavoriteHandler>();
        services.AddScoped<RemoveFavoriteHandler>();
        services.AddScoped<GetFavoritesHandler>();
        services.AddScoped<GetFavoriteIdsHandler>();

        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
