using RynekIT.Domain.Offers;

namespace RynekIT.Application.Analytics.GetSalaryStatsByContract;

public sealed record ContractSalaryStats(
    EmploymentType EmploymentType,
    int OfferCount,
    decimal? LowerQuartileSalary,
    decimal? MedianSalary,
    decimal? UpperQuartileSalary,
    string SalaryCurrency);
