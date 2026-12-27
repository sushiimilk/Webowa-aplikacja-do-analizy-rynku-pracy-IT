using RynekIT.Application.Cvs.AnalyzeCv;

namespace RynekIT.Application.UnitTests.Cvs;

public class SkillExtractorTests
{
    private static readonly Dictionary<string, string> Dictionary = new()
    {
        ["python"] = "python",
        ["java"] = "java",
        ["javascript"] = "javascript",
        ["c#"] = "c#",
        ["c++"] = "c++",
        [".net"] = ".net",
        ["node"] = "node",
        ["node.js"] = "node",
        ["power bi"] = "power bi",
        ["sql"] = "sql",
        ["go"] = "go",
        ["golang"] = "go",
        ["c"] = "c",
        ["rest"] = "rest api",
        ["rest api"] = "rest api",
        ["swift"] = "swift",
        ["pl/sql"] = "pl/sql",
        ["pl sql"] = "pl/sql",
        ["active directory"] = "active directory",
        ["ad"] = "active directory",
        ["azure"] = "azure",
        ["entra id"] = "entra id",
        ["azure ad"] = "entra id",
        ["azure active directory"] = "entra id",
    };

    private static IReadOnlySet<string> Extract(string text) => SkillExtractor.Extract(text, Dictionary);

    [Fact]
    public void IgnoresCase()
    {
        Assert.Equal(["python", "sql"], Extract("PYTHON, Sql").Order());
    }

    [Fact]
    public void MapsAliasesToCanonicalName()
    {
        Assert.Equal(["node"], Extract("Backend w Node.js"));
    }

    [Fact]
    public void RecognizesNamesWithSymbols()
    {
        Assert.Equal([".net", "c#", "c++"], Extract("Stack: C#/.NET, C++.").Order());
    }

    [Fact]
    public void MatchesWholeWordsOnly()
    {
        Assert.Equal(["javascript"], Extract("Frontend w JavaScript"));
    }

    [Fact]
    public void RecognizesMultiWordNames()
    {
        Assert.Equal(["power bi"], Extract("Raporty w Power BI"));
    }

    [Fact]
    public void IgnoresTrailingPunctuation()
    {
        Assert.Equal(["java", "python"], Extract("Znam Java. Uczę się (Python).").Order());
    }

    [Theory]
    [InlineData("SOAP, REST, GraphQL", true)]
    [InlineData("Integracje przez Rest API", true)]
    [InlineData("I worked with the rest of the team", false)]
    public void Rest_RequiresUppercaseOrFullName(string text, bool expected)
    {
        Assert.Equal(expected, Extract(text).Contains("rest api"));
    }

    [Fact]
    public void RecognizesNameWithSlashThroughAlias()
    {
        Assert.Equal(["pl/sql", "sql"], Extract("Procedury w PL/SQL").Order());
    }

    [Theory]
    [InlineData("Projekt w Go", true)]
    [InlineData("Projekt w golang", true)]
    [InlineData("Zrobiłem go sam, go-to osoba", false)]
    public void Go_RequiresExactSpellingOrAlias(string text, bool expected)
    {
        Assert.Equal(expected, Extract(text).Contains("go"));
    }

    [Theory]
    [InlineData("Języki: C, Python", true)]
    [InlineData("napisane w c", false)]
    public void C_RequiresCapitalLetter(string text, bool expected)
    {
        Assert.Equal(expected, Extract(text).Contains("c"));
    }

    [Theory]
    [InlineData("Windows Server, AD, DNS", true)]
    [InlineData("Administracja Active Directory", true)]
    [InlineData("Raporty ad hoc", false)]
    public void Ad_RequiresUppercaseOrFullName(string text, bool expected)
    {
        Assert.Equal(expected, Extract(text).Contains("active directory"));
    }

    [Theory]
    [InlineData("Logowanie przez Azure AD", false)]
    [InlineData("Logowanie przez Azure Active Directory", false)]
    [InlineData("Azure AD oraz lokalne AD", true)]
    public void AzureAd_IsEntraId_NotActiveDirectory(string text, bool hasActiveDirectory)
    {
        var skills = Extract(text);

        Assert.Contains("azure", skills);
        Assert.Contains("entra id", skills);
        Assert.Equal(hasActiveDirectory, skills.Contains("active directory"));
    }

    [Theory]
    [InlineData("Aplikacje iOS w Swift", true)]
    [InlineData("swift, xcode, git", true)]
    [InlineData("Obsługa przelewów SWIFT i SEPA", false)]
    public void Swift_IsNotConfusedWithBankTransfers(string text, bool expected)
    {
        Assert.Equal(expected, Extract(text).Contains("swift"));
    }

    [Fact]
    public void EmptyDictionary_ReturnsNothing()
    {
        Assert.Empty(SkillExtractor.Extract("Python", new Dictionary<string, string>()));
    }
}
