using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Domain.Skills;

namespace RynekIT.Application.Cvs.AnalyzeCv;

public sealed class AnalyzeCvHandler(IAppDbContext db, ICvTextReader textReader)
{
    public async Task<CvAnalysis> HandleAsync(AnalyzeCvCommand command, CancellationToken cancellationToken)
    {
        var text = await textReader.ReadTextAsync(command.Content, command.FileName, cancellationToken);

        var technologies = await db.Skills
            .AsNoTracking()
            .Where(s => s.Category == SkillCategory.Technology)
            .Select(s => new { s.Id, s.Name })
            .ToListAsync(cancellationToken);

        var aliases = await db.SkillAliases
            .AsNoTracking()
            .Where(a => a.Skill.Category == SkillCategory.Technology)
            .Select(a => new { a.Alias, a.Skill.Name })
            .ToListAsync(cancellationToken);

        var dictionary = technologies.ToDictionary(s => s.Name, s => s.Name);
        foreach (var alias in aliases)
        {
            dictionary.TryAdd(alias.Alias, alias.Name);
        }

        var cvSkills = SkillExtractor.Extract(text, dictionary);
        var cvSkillIds = technologies.Where(s => cvSkills.Contains(s.Name)).Select(s => s.Id).ToList();
        var skills = cvSkills.Order().ToList();

        if (cvSkillIds.Count == 0)
        {
            return new CvAnalysis(skills, []);
        }

        var matchingOfferIds = db.OfferSkills
            .Where(os => cvSkillIds.Contains(os.SkillId))
            .Select(os => os.OfferId);

        var offerSkills = await db.OfferSkills
            .AsNoTracking()
            .Where(os => os.Skill.Category == SkillCategory.Technology && matchingOfferIds.Contains(os.OfferId))
            .Select(os => new { os.OfferId, os.Skill.Name })
            .ToListAsync(cancellationToken);

        var ranked = offerSkills
            .GroupBy(os => os.OfferId)
            .Select(g =>
            {
                var required = g.Select(os => os.Name).Order().ToList();
                var matched = required.Where(cvSkills.Contains).ToList();
                var missing = required.Except(matched).ToList();
                var offerCoverage = (double)matched.Count / required.Count;
                var cvCoverage = (double)matched.Count / cvSkills.Count;
                var score = 2 * offerCoverage * cvCoverage / (offerCoverage + cvCoverage);
                var percent = (int)Math.Round(100 * offerCoverage, MidpointRounding.AwayFromZero);

                return new { OfferId = g.Key, Score = score, Percent = percent, Matched = matched, Missing = missing };
            })
            .OrderByDescending(r => r.Score)
            .ThenByDescending(r => r.Percent)
            .ThenByDescending(r => r.Matched.Count)
            .ThenByDescending(r => r.OfferId)
            .Take(AnalyzeCvCommand.MaxMatches)
            .ToList();

        var rankedIds = ranked.Select(r => r.OfferId).ToList();
        var offers = await db.Offers
            .AsNoTracking()
            .Where(o => rankedIds.Contains(o.Id))
            .Select(o => new { o.Id, o.Title, Company = o.Company.Name, o.Source, o.SourceUrl })
            .ToDictionaryAsync(o => o.Id, cancellationToken);

        var matches = ranked
            .Select(r =>
            {
                var offer = offers[r.OfferId];
                return new CvOfferMatch(offer.Id, offer.Title, offer.Company, offer.Source, offer.SourceUrl, r.Percent, r.Matched, r.Missing);
            })
            .ToList();

        return new CvAnalysis(skills, matches);
    }
}
