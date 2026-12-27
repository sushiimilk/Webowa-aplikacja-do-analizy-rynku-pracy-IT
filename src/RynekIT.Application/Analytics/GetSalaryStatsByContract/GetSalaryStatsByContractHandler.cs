using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Application.Analytics.GetMarketSummary;
using RynekIT.Domain.Offers;

namespace RynekIT.Application.Analytics.GetSalaryStatsByContract;

public sealed class GetSalaryStatsByContractHandler(IAppDbContext db)
{
    public static readonly IReadOnlyList<EmploymentType> ContractTypes = [EmploymentType.Permanent, EmploymentType.B2B];

    public async Task<IReadOnlyList<ContractSalaryStats>> HandleAsync(
        GetSalaryStatsByContractQuery query,
        CancellationToken cancellationToken)
    {
        if (OfferSkillFilter.Normalize(query.Skill) is not null)
        {
            return await GetForTechnologyAsync(query.Skill, cancellationToken);
        }

        var rows = await db.SalaryStatsByContract
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return ContractTypes
            .Select(type => rows.FirstOrDefault(r => r.EmploymentType == type) is { } row
                ? new ContractSalaryStats(
                    type,
                    row.OfferCount,
                    row.LowerQuartileSalary,
                    row.MedianSalary,
                    row.UpperQuartileSalary,
                    row.SalaryCurrency.Trim())
                : Empty(type))
            .ToList();
    }

    private async Task<IReadOnlyList<ContractSalaryStats>> GetForTechnologyAsync(
        string? skill,
        CancellationToken cancellationToken)
    {
        var salaries = await db.Offers
            .AsNoTracking()
            .WithTechnology(skill)
            .SelectMany(o => o.Salaries)
            .Where(s => s.EmploymentType == EmploymentType.Permanent || s.EmploymentType == EmploymentType.B2B)
            .Where(s => s.SalaryMinNormalized != null || s.SalaryMaxNormalized != null)
            .Select(s => new { s.EmploymentType, Min = s.SalaryMinNormalized, Max = s.SalaryMaxNormalized })
            .ToListAsync(cancellationToken);

        return ContractTypes
            .Select(type =>
            {
                var midpoints = salaries
                    .Where(s => s.EmploymentType == type)
                    .Select(s => ((s.Min ?? s.Max)!.Value + (s.Max ?? s.Min)!.Value) / 2)
                    .Order()
                    .ToList();

                return midpoints.Count == 0
                    ? Empty(type)
                    : new ContractSalaryStats(
                        type,
                        midpoints.Count,
                        Percentile(midpoints, 0.25m),
                        Percentile(midpoints, 0.5m),
                        Percentile(midpoints, 0.75m),
                        GetMarketSummaryHandler.SalaryCurrency);
            })
            .ToList();
    }

    private static ContractSalaryStats Empty(EmploymentType type) =>
        new(type, 0, null, null, null, GetMarketSummaryHandler.SalaryCurrency);

    private static decimal Percentile(List<decimal> sorted, decimal fraction)
    {
        var position = (sorted.Count - 1) * fraction;
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        var value = sorted[lower] + (sorted[upper] - sorted[lower]) * (position - lower);

        return Math.Round(value, 0, MidpointRounding.AwayFromZero);
    }
}
