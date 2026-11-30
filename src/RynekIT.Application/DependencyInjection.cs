using Microsoft.Extensions.DependencyInjection;
using RynekIT.Application.Analytics.GetMarketSummary;
using RynekIT.Application.Analytics.GetSkillDemand;
using RynekIT.Application.Offers.SearchOffers;

namespace RynekIT.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<SearchOffersHandler>();
        services.AddScoped<GetMarketSummaryHandler>();
        services.AddScoped<GetSkillDemandHandler>();

        return services;
    }
}
