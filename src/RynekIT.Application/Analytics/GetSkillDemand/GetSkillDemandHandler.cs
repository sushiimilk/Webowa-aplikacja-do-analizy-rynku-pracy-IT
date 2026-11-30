using Microsoft.EntityFrameworkCore;
using RynekIT.Application.Abstractions;
using RynekIT.Domain.Skills;

namespace RynekIT.Application.Analytics.GetSkillDemand;

public sealed class GetSkillDemandHandler(IAppDbContext db)
{
    public async Task<IReadOnlyList<SkillDemand>> HandleAsync(GetSkillDemandQuery query, CancellationToken cancellationToken)
    {
        var top = Math.Clamp(query.Top, 1, GetSkillDemandQuery.MaxTop);

        var offerCount = await db.Offers.CountAsync(cancellationToken);
        if (offerCount == 0)
        {
            return [];
        }

        // Tylko Technology: Role i Level to tagi typu "dev" czy "senior", a w Other trafiaja glownie
        // branze i inne tagi niebedace technologiami (np. "digital nomad", "medical", "finance").
        var counts = await db.OfferSkills
            .AsNoTracking()
            .Where(os => os.Skill.Category == SkillCategory.Technology)
            .GroupBy(os => os.Skill.Name)
            .Select(g => new { Skill = g.Key, OfferCount = g.Count() })
            .OrderByDescending(x => x.OfferCount)
            .ThenBy(x => x.Skill)
            .Take(top)
            .ToListAsync(cancellationToken);

        return counts
            .Select(x => new SkillDemand(x.Skill, x.OfferCount, x.OfferCount / (double)offerCount))
            .ToList();
    }
}
