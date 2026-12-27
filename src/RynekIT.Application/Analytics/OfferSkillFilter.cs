using RynekIT.Domain.Offers;
using RynekIT.Domain.Skills;

namespace RynekIT.Application.Analytics;

internal static class OfferSkillFilter
{
    public static string? Normalize(string? skill) =>
        string.IsNullOrWhiteSpace(skill) ? null : skill.Trim().ToLowerInvariant();

    public static IQueryable<Offer> WithTechnology(this IQueryable<Offer> offers, string? skill)
    {
        var name = Normalize(skill);

        return name is null
            ? offers
            : offers.Where(o => o.OfferSkills.Any(os =>
                os.Skill.Category == SkillCategory.Technology && os.Skill.Name == name));
    }
}
