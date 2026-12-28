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
            .ThenInclude(o => o.OfferSkills)
            .ThenInclude(s => s.Skill)
            .Where(s => s.EmploymentType == EmploymentType.Permanent || s.EmploymentType == EmploymentType.B2B)
            .OrderBy(s => s.Id)
            .ToListAsync(cancellationToken);

        var known = salaries
            .Where(s => s.SalaryMinNormalized != null || s.SalaryMaxNormalized != null)
            .Select(SalaryInput.From)
            .ToList();
        var hidden = salaries
            .Where(s => s.SalaryMin == null && s.SalaryMax == null)
            .ToList();
        var baselineMae = Mae(known, MedianBaseline.Predict);
        var modelMae = Mae(known, SalaryModel.Predict);

        return new EstimationReport(known.Count, hidden.Count, baselineMae, modelMae);
    }

    // cała firma jest w jednej części, bo ta sama oferta bywa wystawiona osobno dla każdego miasta
    private static double Mae(
        List<SalaryInput> rows,
        Func<IReadOnlyList<SalaryInput>, IReadOnlyList<SalaryInput>, IReadOnlyList<float>> predict
        )
    {
        var errors = new List<double>();

        for (var fold = 0; fold < FoldCount; fold++)
        {
            var train = rows.Where(r => r.CompanyId % FoldCount != fold).ToList();
            var test = rows.Where(r => r.CompanyId % FoldCount == fold).ToList();

            var predicted = predict(train, test);
            errors.AddRange(test.Zip(predicted, (row, value) => (double)Math.Abs(value - row.Label)));
        }

        return errors.Average();
    }
}