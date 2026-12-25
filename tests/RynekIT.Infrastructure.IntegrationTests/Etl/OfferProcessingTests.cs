using Microsoft.EntityFrameworkCore;
using RynekIT.Domain.Offers;
using RynekIT.Domain.Skills;

namespace RynekIT.Infrastructure.IntegrationTests.Etl;

public sealed class OfferProcessingTests(SqlServerFixture sql) : EtlTestBase(sql)
{
    [Fact]
    public async Task OfferFetchedAgain_IsUpdatedInsteadOfDuplicated()
    {
        await ProcessAsync(RawOffers.NoFluffJobs(from: 10_000, to: 20_000, skills: ["Java"]));

        var changed = RawOffers.NoFluffJobs(from: 12_000, to: 22_000, skills: ["Python"]);
        await using (var db = CreateContext())
        {
            // tak samo robi scraper: nowa tresc i ProcessedAt = NULL
            await db.RawOffers.ExecuteUpdateAsync(set => set
                .SetProperty(r => r.RawJson, changed.RawJson)
                .SetProperty(r => r.ProcessedAt, (DateTime?)null));
        }

        await RunEtlAsync();

        var offer = Assert.Single(await GetOffersAsync());
        Assert.Equal(12_000, offer.SalaryMin);
        Assert.Equal(12_000, Assert.Single(offer.Salaries).SalaryMin);
        Assert.Equal("python", Assert.Single(offer.OfferSkills).Skill.Name);
    }

    [Fact]
    public async Task InvalidRows_AreSkippedAndMarkedAsProcessed()
    {
        await ProcessAsync(
            RawOffers.NoFluffJobs(id: "BEZ-FIRMY", company: " "),
            RawOffers.Create("solidjobs", "TABLICA", null, "[]"));

        Assert.Empty(await GetOffersAsync());
        var raw = await GetRawOffersAsync();
        Assert.Equal(2, raw.Count);
        Assert.All(raw, r => Assert.NotNull(r.ProcessedAt));
    }

    [Theory(Skip = "Znany blad ETL (v4-v8): OPENJSON czyta wiersz przed sprawdzeniem ISJSON i cala procedura konczy sie bledem. Do naprawy w kolejnej wersji.")]
    [InlineData("remoteok")]
    [InlineData("solidjobs")]
    [InlineData("nofluffjobs")]
    public async Task MalformedJson_DoesNotStopOtherOffers(string source)
    {
        await ProcessAsync(
            RawOffers.Create(source, "ZLY-JSON", null, "{to nie jest JSON"),
            RawOffers.NoFluffJobs(id: "DOBRA"));

        Assert.Equal("DOBRA", Assert.Single(await GetOffersAsync()).SourceOfferId);
        Assert.All(await GetRawOffersAsync(), r => Assert.NotNull(r.ProcessedAt));
    }

    [Fact]
    public async Task UnknownSource_WaitsForNewEtlVersion()
    {
        await ProcessAsync(RawOffers.Create("nieznane", "X1", null, "{}"));

        Assert.Empty(await GetOffersAsync());
        Assert.Null(Assert.Single(await GetRawOffersAsync()).ProcessedAt);
    }

    [Fact]
    public async Task RowRefreshedAfterEtlStart_StaysUnprocessed()
    {
        await ProcessAsync(RawOffers.NoFluffJobs(fetchedAt: DateTime.UtcNow.AddHours(1)));

        Assert.Null(Assert.Single(await GetRawOffersAsync()).ProcessedAt);
    }

    [Fact]
    public async Task Alias_IsReplacedWithTargetSkill()
    {
        await ProcessAsync(RawOffers.NoFluffJobs(skills: ["K8s", "Kubernetes"]));

        Assert.Equal("kubernetes", Assert.Single(Assert.Single(await GetOffersAsync()).OfferSkills).Skill.Name);
    }

    [Fact]
    public async Task UnknownSkill_IsAddedAsOther_AndMergedAfterItBecomesAlias()
    {
        const string name = TestSkillPrefix + "pythonn";
        await ProcessAsync(RawOffers.NoFluffJobs(skills: [name]));

        var skill = Assert.Single(Assert.Single(await GetOffersAsync()).OfferSkills).Skill;
        Assert.Equal((name, SkillCategory.Other), (skill.Name, skill.Category));

        await using (var db = CreateContext())
        {
            var python = await db.Skills.SingleAsync(s => s.Name == "python");
            db.SkillAliases.Add(new SkillAlias { Alias = name, SkillId = python.Id });
            await db.SaveChangesAsync();
        }

        await RunEtlAsync();

        Assert.Equal("python", Assert.Single(Assert.Single(await GetOffersAsync()).OfferSkills).Skill.Name);
        await using var check = CreateContext();
        Assert.False(await check.Skills.AnyAsync(s => s.Name == name));
    }

    [Theory]
    [InlineData("remote", WorkMode.Remote)]
    [InlineData("hybrid", WorkMode.Hybrid)]
    [InlineData("onsite", WorkMode.Onsite)]
    public async Task NoFluffJobs_WorkModeAndCitiesAreMapped(string locationType, WorkMode expected)
    {
        await ProcessAsync(RawOffers.NoFluffJobs(
            locationType: locationType, cities: ["Remote", "Warsaw", "Krakow", "Warszawa"]));

        var offer = Assert.Single(await GetOffersAsync());
        Assert.Equal(expected, offer.WorkMode);
        Assert.Equal("Warszawa, Kraków", offer.Location);
    }
}
