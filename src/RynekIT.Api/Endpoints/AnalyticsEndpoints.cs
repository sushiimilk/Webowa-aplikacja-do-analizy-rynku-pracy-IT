using RynekIT.Application.Analytics.GetMarketSummary;
using RynekIT.Application.Analytics.GetSalaryStatsByContract;
using RynekIT.Application.Analytics.GetSkillDemand;

namespace RynekIT.Api.Endpoints;

public static class AnalyticsEndpoints
{
    public static IEndpointRouteBuilder MapAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/analytics").WithTags("Analytics");

        group.MapGet("/summary", GetMarketSummary).WithName("GetMarketSummary");
        group.MapGet("/skills", GetSkillDemand).WithName("GetSkillDemand");
        group.MapGet("/salaries/contracts", GetSalaryStatsByContract).WithName("GetSalaryStatsByContract");

        return app;
    }

    private static async Task<IResult> GetMarketSummary(
        string? skill,
        GetMarketSummaryHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMarketSummaryQuery(skill), cancellationToken);

        return TypedResults.Ok(result);
    }

    private static async Task<IResult> GetSalaryStatsByContract(
        string? skill,
        GetSalaryStatsByContractHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetSalaryStatsByContractQuery(skill), cancellationToken);

        return TypedResults.Ok(result);
    }

    private static async Task<IResult> GetSkillDemand(
        int? top,
        GetSkillDemandHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new GetSkillDemandQuery(top ?? GetSkillDemandQuery.DefaultTop);
        var result = await handler.HandleAsync(query, cancellationToken);

        return TypedResults.Ok(result);
    }
}
