using RynekIT.Domain.Offers;

namespace RynekIT.Application.Cvs.AnalyzeCv;

public sealed record AnalyzeCvCommand(Stream Content, string FileName, Seniority? Level = null)
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;
    public const int MaxMatches = 10;
    public const int MinCommonSkills = 2;
    public static readonly IReadOnlyList<Seniority> AllowedLevels = [Seniority.Junior, Seniority.Mid, Seniority.Senior];
    public static readonly IReadOnlyList<string> AllowedExtensions = [".pdf", ".docx", ".txt"];

    public static string? Validate(string fileName, long length)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (!AllowedExtensions.Contains(extension))
        {
            return $"Nieobsługiwany format pliku. Dozwolone: {string.Join(", ", AllowedExtensions)}.";
        }

        if (length == 0)
        {
            return "Plik jest pusty.";
        }

        if (length > MaxFileSizeBytes)
        {
            return $"Plik jest za duży (maks. {MaxFileSizeBytes / 1024 / 1024} MB).";
        }

        return null;
    }

    public static bool TryParseLevel(string? value, out Seniority? level)
    {
        level = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        foreach (var allowed in AllowedLevels)
        {
            if (string.Equals(allowed.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                level = allowed;
                return true;
            }
        }

        return false;
    }
}
