using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Domain.Offers;

namespace RynekIT.SalaryEstimator;

public static class SalaryEstimation
{
    private const int FoldCount = 5;

    public static async Task<EstimationReport> RefreshAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var salaries = await db.OfferSalaries
            .Include(s => s.Offer)
            .Where(s => s.EmploymentType == EmploymentType.Permanent || s.EmploymentType == EmploymentType.B2B)
            .ToListAsync(cancellationToken);

        var known = salaries
            .Where(s => s.SalaryMinNormalized != null || s.SalaryMaxNormalized != null)
            .Select(SalaryInput.From)
            .ToList();
        var hidden = salaries
            .Where(s => s.SalaryMin == null && s.SalaryMax == null)
            .ToList();

        return new EstimationReport(known.Count, hidden.Count, BaselineMae(known));
    }

    // cała firma jest w jednej części, bo ta sama oferta bywa wystawiona osobno dla każdego miasta
    private static double BaselineMae(List<SalaryInput> rows)
    {
        var errors = new List<double>();

        for (var fold = 0; fold < FoldCount; fold++)
        {
            var train = rows.Where(r => r.CompanyId % FoldCount != fold).ToList();
            var test = rows.Where(r => r.CompanyId % FoldCount == fold).ToList();

            var baseline = new MedianBaseline(train);
            errors.AddRange(test.Select(r => (double)Math.Abs(baseline.Predict(r) - r.Label)));
        }

        return errors.Average();
    }
}