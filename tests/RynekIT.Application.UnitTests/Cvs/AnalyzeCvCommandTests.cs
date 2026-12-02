using RynekIT.Application.Cvs.AnalyzeCv;

namespace RynekIT.Application.UnitTests.Cvs;

public class AnalyzeCvCommandTests
{
    [Theory]
    [InlineData("cv.pdf")]
    [InlineData("CV.DOCX")]
    [InlineData("cv.txt")]
    public void Validate_AllowedFile_ReturnsNull(string fileName)
    {
        Assert.Null(AnalyzeCvCommand.Validate(fileName, 1024));
    }

    [Theory]
    [InlineData("cv.doc", 1024)]
    [InlineData("cv", 1024)]
    [InlineData("cv.pdf", 0)]
    [InlineData("cv.pdf", AnalyzeCvCommand.MaxFileSizeBytes + 1)]
    public void Validate_InvalidFile_ReturnsError(string fileName, long length)
    {
        Assert.NotNull(AnalyzeCvCommand.Validate(fileName, length));
    }
}
