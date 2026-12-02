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

    [Fact]
    public void EmptyDictionary_ReturnsNothing()
    {
        Assert.Empty(SkillExtractor.Extract("Python", new Dictionary<string, string>()));
    }
}
