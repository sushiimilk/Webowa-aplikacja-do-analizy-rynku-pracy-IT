namespace RynekIT.Application.Analytics.GetMarketSummary;

/// <param name="RemoteShare">Udzial ofert zdalnych, od 0 do 1.</param>
/// <param name="MedianSalary">Mediana srodka widelek, null gdy zadna oferta nie podaje wynagrodzenia.</param>
public sealed record MarketSummary(
    int OfferCount,
    double RemoteShare,
    decimal? MedianSalary,
    string SalaryCurrency);
