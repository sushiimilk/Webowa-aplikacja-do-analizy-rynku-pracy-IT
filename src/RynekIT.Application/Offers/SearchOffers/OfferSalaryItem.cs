using RynekIT.Domain.Offers;

namespace RynekIT.Application.Offers.SearchOffers;

public sealed record OfferSalaryItem(
    EmploymentType? EmploymentType,
    decimal? SalaryMin,
    decimal? SalaryMax,
    string? SalaryCurrency,
    SalaryPeriod? SalaryPeriod);
