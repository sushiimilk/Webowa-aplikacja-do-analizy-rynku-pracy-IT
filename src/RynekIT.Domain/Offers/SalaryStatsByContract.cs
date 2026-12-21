namespace RynekIT.Domain.Offers;

public class SalaryStatsByContract
{
    public EmploymentType EmploymentType { get; set; }

    public int OfferCount { get; set; }

    public decimal? LowerQuartileSalary { get; set; }
    public decimal? MedianSalary { get; set; }
    public decimal? UpperQuartileSalary { get; set; }
    public string SalaryCurrency { get; set; } = null!;
}
