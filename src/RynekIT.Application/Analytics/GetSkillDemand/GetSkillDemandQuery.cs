namespace RynekIT.Application.Analytics.GetSkillDemand;

public sealed record GetSkillDemandQuery(int Top = GetSkillDemandQuery.DefaultTop)
{
    public const int DefaultTop = 15;
    public const int MaxTop = 200;
}
