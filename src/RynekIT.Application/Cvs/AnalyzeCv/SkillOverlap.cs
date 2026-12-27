namespace RynekIT.Application.Cvs.AnalyzeCv;

public static class SkillOverlap
{
    private static readonly char[] Separators = [' ', '/'];

    public static int CountIndependent(IReadOnlyCollection<string> skills) =>
        skills.Count(skill => !skills.Any(other => other != skill && Contains(other, skill)));

    private static bool Contains(string longer, string shorter) =>
        $" {ToWords(longer)} ".Contains($" {ToWords(shorter)} ", StringComparison.Ordinal);

    private static string ToWords(string skill) =>
        string.Join(' ', skill.Split(Separators, StringSplitOptions.RemoveEmptyEntries));
}
