using RynekIT.Domain.Offers;

namespace RynekIT.SalaryEstimator;

public sealed class SalaryInput
{
    public int CompanyId { get; set; }
    public string ContractType { get; set; } = "";
    public string Seniority { get; set; } = "";
    public float Label { get; set; }

    public static SalaryInput From(OfferSalary salary)
    {
        var min = salary.SalaryMinNormalized ?? salary.SalaryMaxNormalized ?? 0;
        var max = salary.SalaryMaxNormalized ?? salary.SalaryMinNormalized ?? 0;

        return new SalaryInput
        {
            CompanyId = salary.Offer.CompanyId,
            ContractType = salary.EmploymentType?.ToString() ?? "brak",
            Seniority = salary.Offer.Seniority?.ToString() ?? "brak",
            Label = (float)((min + max) / 2),
        };
    }
}