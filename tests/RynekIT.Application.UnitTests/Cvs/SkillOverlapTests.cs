using RynekIT.Application.Cvs.AnalyzeCv;

namespace RynekIT.Application.UnitTests.Cvs;

public class SkillOverlapTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1, "excel")]
    [InlineData(1, "sql", "sql server")]
    [InlineData(1, "sql", "pl/sql")]
    [InlineData(2, "spring", "spring boot", "spring cloud")]
    [InlineData(2, "java", "javascript")]
    [InlineData(2, "c", "objective-c")]
    [InlineData(2, "react", "typescript")]
    public void CountsSkillContainedInLongerNameOnce(int expected, params string[] skills)
    {
        Assert.Equal(expected, SkillOverlap.CountIndependent(skills));
    }
}
