using RynekIT.Application.Offers.SearchOffers;
using RynekIT.Domain.Offers;

namespace RynekIT.Application.Cvs.AnalyzeCv;

public sealed record CvAnalysis(
    IReadOnlyList<string> Skills,
    bool HasEnoughSkills,
    IReadOnlyList<CvOfferMatch> Matches);

public sealed record CvOfferMatch(
    int OfferId,
    string Title,
    string Company,
    string Source,
    string SourceUrl,
    Seniority? Seniority,
    IReadOnlyList<OfferSalaryItem> Salaries,
    int MatchPercent,
    IReadOnlyList<string> MatchedSkills,
    IReadOnlyList<string> MissingSkills);
