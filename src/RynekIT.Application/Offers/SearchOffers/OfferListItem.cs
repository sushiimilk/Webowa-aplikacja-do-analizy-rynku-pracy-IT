using System.Linq.Expressions;
using RynekIT.Domain.Offers;

namespace RynekIT.Application.Offers.SearchOffers;

public sealed record OfferListItem(
    int Id,
    string Title,
    string Company,
    string? Location,
    WorkMode? WorkMode,
    IReadOnlyList<OfferSalaryItem> Salaries,
    string Source,
    string SourceUrl,
    DateTime? PublishedAt)
{
    public static readonly Expression<Func<Offer, OfferListItem>> FromOffer = o => new OfferListItem(
        o.Id,
        o.Title,
        o.Company.Name,
        o.Location,
        o.WorkMode,
        o.Salaries
            .OrderBy(s => s.Id)
            .Select(s => new OfferSalaryItem(s.EmploymentType, s.SalaryMin, s.SalaryMax, s.SalaryCurrency, s.SalaryPeriod))
            .ToList(),
        o.Source,
        o.SourceUrl,
        o.PublishedAt);
}
