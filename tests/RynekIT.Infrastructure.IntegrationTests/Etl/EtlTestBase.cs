using Microsoft.EntityFrameworkCore;
using RynekIT.Domain.Offers;
using RynekIT.Infrastructure.Persistence;
using RynekIT.Infrastructure.Persistence.Staging;

namespace RynekIT.Infrastructure.IntegrationTests.Etl;

/// <summary>Czysci oferty przed kazdym testem. Slownik technologii z migracji zostaje.</summary>
[Collection(SqlServerCollection.Name)]
public abstract class EtlTestBase(SqlServerFixture sql) : IAsyncLifetime
{
    /// <summary>Przedrostek skilli i aliasow dodawanych przez testy, zeby dalo sie je posprzatac.</summary>
    protected const string TestSkillPrefix = "etl-test-";

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync("""
            DELETE FROM dbo.Offers;
            DELETE FROM dbo.Companies;
            DELETE FROM dbo.AspNetUsers;
            DELETE FROM dbo.SkillAliases WHERE Alias LIKE N'etl-test-%';
            DELETE FROM dbo.Skills WHERE Name LIKE N'etl-test-%';
            DELETE FROM stg.RawOffers;
            DELETE FROM stg.ScrapeRuns;
            """);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    protected AppDbContext CreateContext() => sql.CreateContext();

    protected async Task StageAsync(params RawOffer[] offers)
    {
        await using var db = CreateContext();
        db.RawOffers.AddRange(offers);
        await db.SaveChangesAsync();
    }

    protected async Task RunEtlAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync("EXEC stg.usp_ProcessRawOffers");
    }

    protected async Task ProcessAsync(params RawOffer[] offers)
    {
        await StageAsync(offers);
        await RunEtlAsync();
    }

    protected async Task AddScrapeRunAsync(DateTime startedAt, bool completed = true, string source = "nofluffjobs")
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO stg.ScrapeRuns (Source, StartedAt, Completed) VALUES ({source}, {startedAt}, {completed})");
    }

    protected async Task<List<Offer>> GetOffersAsync()
    {
        await using var db = CreateContext();
        return await db.Offers
            .AsNoTracking()
            .Include(o => o.Company)
            .Include(o => o.Salaries)
            .Include(o => o.OfferSkills).ThenInclude(os => os.Skill)
            .OrderBy(o => o.SourceOfferId)
            .ToListAsync();
    }

    protected async Task<List<RawOffer>> GetRawOffersAsync()
    {
        await using var db = CreateContext();
        return await db.RawOffers.AsNoTracking().OrderBy(r => r.SourceOfferId).ToListAsync();
    }
}
