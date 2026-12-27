using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Domain.Offers;

namespace RynekIT.Application.Analytics.GetMarketSummary;

public sealed class GetMarketSummaryHandler(IAppDbContext db)
{
    public const string SalaryCurrency = "PLN";

    public async Task<MarketSummary> HandleAsync(GetMarketSummaryQuery query, CancellationToken cancellationToken)
    {
        var offers = db.Offers.AsNoTracking().WithTechnology(query.Skill);

        var offerCount = await offers.CountAsync(cancellationToken);
        var remoteCount = await offers.CountAsync(o => o.WorkMode == WorkMode.Remote, cancellationToken);

        var salaries = await offers
            .Where(o => o.SalaryMinNormalized != null || o.SalaryMaxNormalized != null)
            .Select(o => new { SalaryMin = o.SalaryMinNormalized, SalaryMax = o.SalaryMaxNormalized })
            .ToListAsync(cancellationToken);

        // srodek widelek; gdy podana jest tylko jedna granica, bierzemy ja
        var midpoints = salaries
            .Select(s => ((s.SalaryMin ?? s.SalaryMax)!.Value + (s.SalaryMax ?? s.SalaryMin)!.Value) / 2)
            .ToList();

        return new MarketSummary(
            offerCount,
            offerCount == 0 ? 0 : remoteCount / (double)offerCount,
            Median(midpoints),
            SalaryCurrency);
    }

    private static decimal? Median(List<decimal> values)
    {
        if (values.Count == 0)
        {
            return null;
        }

        values.Sort();
        var middle = values.Count / 2;
        var median = values.Count % 2 == 1
            ? values[middle]
            : (values[middle - 1] + values[middle]) / 2;

        return Math.Round(median, 0, MidpointRounding.AwayFromZero);
    }
}
