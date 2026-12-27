using System.Net;

namespace RynekIT.Api.IntegrationTests.Cvs;

public class CvEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData(null, HttpStatusCode.OK)]
    [InlineData("", HttpStatusCode.OK)]
    [InlineData("Junior", HttpStatusCode.OK)]
    [InlineData("Lead", HttpStatusCode.BadRequest)]
    [InlineData("99", HttpStatusCode.BadRequest)]
    [InlineData("Foo", HttpStatusCode.BadRequest)]
    public async Task Analyze_ValidatesLevel(string? level, HttpStatusCode expected)
    {
        using var client = factory.CreateHttpsClient();
        using var form = new MultipartFormDataContent
        {
            { new StringContent("Java, SQL"), "file", "cv.txt" },
        };
        if (level is not null)
        {
            form.Add(new StringContent(level), "level");
        }

        using var response = await client.PostAsync("/api/cv/analyze", form);

        Assert.Equal(expected, response.StatusCode);
    }
}
