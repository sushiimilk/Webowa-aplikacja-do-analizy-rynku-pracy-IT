using System.Text.Json;
using RynekIT.Infrastructure.Persistence.Staging;

namespace RynekIT.Infrastructure.IntegrationTests.Etl;

/// <summary>Przykladowe wiersze stagingu w takim ksztalcie, w jakim zapisuje je scraper.</summary>
internal static class RawOffers
{
    public static RawOffer NoFluffJobs(
        string id = "NFJ00001",
        string type = "permanent",
        decimal? from = 10_000,
        decimal? to = 20_000,
        string currency = "PLN",
        string period = "Month",
        string? company = "Acme",
        string[]? skills = null,
        string locationType = "hybrid",
        string[]? cities = null,
        DateTime? fetchedAt = null) =>
        Create("nofluffjobs", id, fetchedAt, new
        {
            reference = id,
            name = company,
            title = "Programista",
            seniority = new[] { "Mid" },
            fullyRemote = false,
            posted = 1_796_047_976_576,
            location = new
            {
                type = locationType,
                places = (cities ?? ["Warszawa"]).Select(city => new { city }),
            },
            salary = new { from, to, type, currency, period, disclosedAt = "VISIBLE" },
            tiles = new
            {
                values = (skills ?? ["Java"])
                    .Select(value => new { value, type = "requirement" })
                    .Prepend(new { value = "backend", type = "category" }),
            },
        });

    public static RawOffer SolidJobs(
        string id = "SOLID001",
        SolidSalary? salary = null,
        SolidSalary? secondarySalary = null,
        DateTime? fetchedAt = null) =>
        Create("solidjobs", id, fetchedAt, new
        {
            jobOfferKey = id,
            title = "Programista",
            company = "Initech",
            locations = new[] { "Kraków" },
            isRemote = false,
            isHybrid = true,
            experienceLevel = "Regular",
            skills = new[] { new { name = "C#", level = "Expert" } },
            description = "Opis",
            validFrom = "2026-11-20T09:00:00+01:00",
            salary,
            secondarySalary,
        });

    public static RawOffer RemoteOk(
        string id = "ROK00001",
        decimal salaryMin = 60_000,
        decimal salaryMax = 120_000,
        DateTime? fetchedAt = null) =>
        Create("remoteok", id, fetchedAt, new
        {
            id,
            company = "Globex",
            position = "Developer",
            location = "Worldwide",
            salary_min = salaryMin,
            salary_max = salaryMax,
            date = "2026-11-20T09:00:00+00:00",
            description = "Opis",
            tags = new[] { "python" },
        });

    public static RawOffer Create(string source, string id, DateTime? fetchedAt, object content) => new()
    {
        Source = source,
        SourceOfferId = id,
        SourceUrl = $"https://example.com/{id}",
        RawJson = content as string ?? JsonSerializer.Serialize(content),
        // pol godziny temu: ETL zostawia na pozniej wiersze pobrane po swoim starcie
        FetchedAt = fetchedAt ?? DateTime.UtcNow.AddMinutes(-30),
    };
}

/// <summary>Nazwy pol jak w JSON-ie SOLID.Jobs.</summary>
internal sealed record SolidSalary(
    string employmentType,
    decimal from,
    decimal to,
    string currency = "PLN",
    string period = "Month");
