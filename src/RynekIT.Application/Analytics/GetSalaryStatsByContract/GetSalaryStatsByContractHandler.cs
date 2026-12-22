using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Application.Analytics.GetMarketSummary;
using RynekIT.Domain.Offers;

namespace RynekIT.Application.Analytics.GetSalaryStatsByContract;

public sealed class GetSalaryStatsByContractHandler(IAppDbContext db)
{
    public static readonly IReadOnlyList<EmploymentType> ContractTypes = [EmploymentType.Permanent, EmploymentType.B2B];

    public async Task<IReadOnlyList<ContractSalaryStats>> HandleAsync(CancellationToken cancellationToken)
    {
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
                : new ContractSalaryStats(type, 0, null, null, null, GetMarketSummaryHandler.SalaryCurrency))
            .ToList();
    }
}
