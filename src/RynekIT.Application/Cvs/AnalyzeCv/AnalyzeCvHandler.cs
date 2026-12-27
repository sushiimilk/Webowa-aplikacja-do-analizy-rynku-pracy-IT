using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Domain.Offers;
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

        if (SkillOverlap.CountIndependent(skills) < AnalyzeCvCommand.MinCommonSkills)
        {
            return new CvAnalysis(skills, false, []);
        }

        var candidates = db.Offers
            .AsNoTracking()
            .Where(o => o.OfferSkills.Count(os => cvSkillIds.Contains(os.SkillId)) >= AnalyzeCvCommand.MinCommonSkills);

        if (command.Level is { } level)
        {
            var levels = Enum.GetValues<Seniority>()
                .Where(s => Math.Abs((int)s - (int)level) <= 1)
                .Select(s => (Seniority?)s)
                .ToList();

            candidates = candidates.Where(o => o.Seniority == null || levels.Contains(o.Seniority));
        }

        var offers = await candidates
            .Select(o => new { o.Id, o.Title, Company = o.Company.Name, o.Source, o.SourceUrl, o.Seniority })
            .ToDictionaryAsync(o => o.Id, cancellationToken);

        var candidateIds = candidates.Select(o => o.Id);
        var offerSkills = await db.OfferSkills
            .AsNoTracking()
            .Where(os => os.Skill.Category == SkillCategory.Technology && candidateIds.Contains(os.OfferId))
            .Select(os => new { os.OfferId, os.Skill.Name })
            .ToListAsync(cancellationToken);

        var matches = offerSkills
            .Where(os => offers.ContainsKey(os.OfferId))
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

                return new { Offer = offers[g.Key], Score = score, Percent = percent, Matched = matched, Missing = missing };
            })
            .Where(r => SkillOverlap.CountIndependent(r.Matched) >= AnalyzeCvCommand.MinCommonSkills)
            .OrderByDescending(r => r.Score)
            .ThenByDescending(r => r.Percent)
            .ThenByDescending(r => r.Matched.Count)
            .ThenByDescending(r => r.Offer.Id)
            .DistinctBy(r => (r.Offer.Company, r.Offer.Title.Trim().ToUpperInvariant(), r.Offer.Seniority))
            .Take(AnalyzeCvCommand.MaxMatches)
            .Select(r => new CvOfferMatch(
                r.Offer.Id,
                r.Offer.Title,
                r.Offer.Company,
                r.Offer.Source,
                r.Offer.SourceUrl,
                r.Offer.Seniority,
                r.Percent,
                r.Matched,
                r.Missing))
            .ToList();

        return new CvAnalysis(skills, true, matches);
    }
}
