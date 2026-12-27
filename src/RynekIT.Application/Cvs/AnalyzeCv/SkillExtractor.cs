using System.Text.RegularExpressions;

namespace RynekIT.Application.Cvs.AnalyzeCv;

public static partial class SkillExtractor
{
    private static readonly Dictionary<string, string> CaseSensitiveNames = new()
    {
        ["go"] = "Go",
        ["c"] = "C",
        ["rest"] = "REST",
        ["ad"] = "AD",
    };

    private static readonly HashSet<string> IgnoredSpellings = ["SWIFT"];

    public static IReadOnlySet<string> Extract(string text, IReadOnlyDictionary<string, string> dictionary)
    {
        var found = new HashSet<string>();
        if (dictionary.Count == 0)
        {
            return found;
        }

        var maxWords = dictionary.Keys.Max(key => key.Split(' ').Length);
        var tokens = Tokens()
            .Matches(AzureAd().Replace(text, "Azure Entra ID"))
            .Select(match => match.Value.Trim('-').TrimEnd('.'))
            .Where(token => token.Length > 0)
            .ToList();

        for (var start = 0; start < tokens.Count; start++)
        {
            for (var words = 1; words <= maxWords && start + words <= tokens.Count; words++)
            {
                var original = string.Join(' ', tokens.GetRange(start, words));
                var phrase = original.ToLowerInvariant();

                if (!dictionary.TryGetValue(phrase, out var skill))
                {
                    continue;
                }

                if (IgnoredSpellings.Contains(original))
                {
                    continue;
                }

                if (CaseSensitiveNames.TryGetValue(phrase, out var spelling) && original != spelling)
                {
                    continue;
                }

                found.Add(skill);
            }
        }

        return found;
    }

    [GeneratedRegex(@"[\p{L}\p{N}#+.\-]+")]
    private static partial Regex Tokens();

    [GeneratedRegex(@"\bAzure\s+(AD|Active\s+Directory)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AzureAd();
}
