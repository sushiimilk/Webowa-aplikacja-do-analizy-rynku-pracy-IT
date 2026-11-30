namespace RynekIT.Application.Analytics.GetSkillDemand;

/// <param name="Share">Udzial ofert wymagajacych technologii, od 0 do 1.</param>
public sealed record SkillDemand(string Skill, int OfferCount, double Share);
