using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Domain.Offers;

namespace RynekIT.Application.Analytics.GetMarketSummary;

public sealed class GetMarketSummaryHandler(IAppDbContext db)
{
    // ETL zapisuje dzis tylko wynagrodzenia roczne w USD (Remote OK). Oferty w innej walucie
    // albo okresie pomijamy, zeby nie liczyc mediany z nieporownywalnych kwot.
    public const string SalaryCurrency = "USD";
    public const SalaryPeriod SalaryPeriod = Domain.Offers.SalaryPeriod.Year;

    public async Task<MarketSummary> HandleAsync(CancellationToken cancellationToken)
    {
        var offers = db.Offers.AsNoTracking();

        var offerCount = await offers.CountAsync(cancellationToken);
        var remoteCount = await offers.CountAsync(o => o.WorkMode == WorkMode.Remote, cancellationToken);

        var salaries = await offers
            .Where(o => o.SalaryCurrency == SalaryCurrency && o.SalaryPeriod == SalaryPeriod)
            .Where(o => o.SalaryMin != null || o.SalaryMax != null)
            .Select(o => new { o.SalaryMin, o.SalaryMax })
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
