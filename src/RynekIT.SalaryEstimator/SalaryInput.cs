using RynekIT.Domain.Offers;

namespace RynekIT.SalaryEstimator;

public sealed class SalaryInput
{
    public int CompanyId { get; set; }
    public string Title { get; set; } = "";
    public string Tags { get; set; } = "";
    public string ContractType { get; set; } = "";
    public string Seniority { get; set; } = "";
    public string City { get; set; } = "";
    public string WorkMode { get; set; } = "";
    public string Source { get; set; } = "";
    public float Label { get; set; }

    public static SalaryInput From(OfferSalary salary)
    {
        var offer = salary.Offer;
        var min = salary.SalaryMinNormalized ?? salary.SalaryMaxNormalized ?? 0;
        var max = salary.SalaryMaxNormalized ?? salary.SalaryMinNormalized ?? 0;

        return new SalaryInput
        {
            CompanyId = offer.CompanyId,
            Title = offer.Title,
            Tags = string.Join(' ', offer.OfferSkills.Select(s => s.Skill.Name).Order()),
            ContractType = salary.EmploymentType?.ToString() ?? "brak",
            Seniority = offer.Seniority?.ToString() ?? "brak",
            City = offer.Location?.Split(',')[0].Trim() ?? "brak",
            WorkMode = offer.WorkMode?.ToString() ?? "brak",
            Source = offer.Source,
            Label = (float)((min + max) / 2),
        };
    }
}