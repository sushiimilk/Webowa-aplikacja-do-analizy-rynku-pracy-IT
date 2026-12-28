using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Domain.Offers;

namespace RynekIT.SalaryEstimator;

public static class SalaryEstimation
{
    public static async Task<EstimationReport> RefreshAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var salaries = db.OfferSalaries
            .Where(s => s.EmploymentType == EmploymentType.Permanent || s.EmploymentType == EmploymentType.B2B);

        var known = await salaries.CountAsync(
            s => s.SalaryMinNormalized != null || s.SalaryMaxNormalized != null, cancellationToken);
        var hidden = await salaries.CountAsync(
            s => s.SalaryMin == null && s.SalaryMax == null, cancellationToken);

        return new EstimationReport(known, hidden);
    }
}