namespace RynekIT.Domain.Offers;

public class OfferSalary
{
    public int Id { get; set; }

    public int OfferId { get; set; }
    public Offer Offer { get; set; } = null!;

    public EmploymentType? EmploymentType { get; set; }

    public decimal? SalaryMin { get; set; }
    public decimal? SalaryMax { get; set; }
    public string? SalaryCurrency { get; set; }
    public SalaryPeriod? SalaryPeriod { get; set; }

    public decimal? SalaryMinNormalized { get; set; }
    public decimal? SalaryMaxNormalized { get; set; }
    public decimal? SalaryEstimateNormalized { get; set; }
}