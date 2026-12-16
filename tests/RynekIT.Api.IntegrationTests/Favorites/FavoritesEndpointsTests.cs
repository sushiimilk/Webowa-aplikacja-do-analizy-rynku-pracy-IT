using System.Net;
using System.Net.Http.Json;
using RynekIT.Domain.Offers;

namespace RynekIT.Api.IntegrationTests.Favorites;

public class FavoritesEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const int OfferId = 101;

    private sealed record FavoriteOfferResponse(int Id, string Title, string Source);

    public Task InitializeAsync() => factory.SeedAsync(db =>
    {
        if (db.Offers.Any(o => o.Id == OfferId))
        {
            return;
        }

        db.Offers.Add(new Offer
        {
            Id = OfferId,
            Company = new Company { Name = "DataForge" },
            Title = "Senior .NET Developer",
            Source = "solidjobs",
            SourceOfferId = "101",
            SourceUrl = "https://example.com/101",
        });
    });

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<HttpClient> CreateLoggedInClientAsync(string email)
    {
        var client = factory.CreateHttpsClient();
        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Haslo1234" });
        register.EnsureSuccessStatusCode();
        return client;
    }

    [Theory]
    [InlineData("GET", "/api/favorites")]
    [InlineData("GET", "/api/favorites/ids")]
    [InlineData("PUT", "/api/favorites/101")]
    [InlineData("DELETE", "/api/favorites/101")]
    public async Task WithoutLogin_ReturnsUnauthorized(string method, string url)
    {
        var response = await factory.CreateHttpsClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AddListAndRemove_Works()
    {
        var client = await CreateLoggedInClientAsync("ulubione@example.com");

        var add = await client.PutAsync($"/api/favorites/{OfferId}", null);
        var favorites = await client.GetFromJsonAsync<List<FavoriteOfferResponse>>("/api/favorites");
        var ids = await client.GetFromJsonAsync<List<int>>("/api/favorites/ids");

        Assert.Equal(HttpStatusCode.NoContent, add.StatusCode);
        var favorite = Assert.Single(favorites!);
        Assert.Equal("Senior .NET Developer", favorite.Title);
        Assert.Equal("solidjobs", favorite.Source);
        Assert.Equal([OfferId], ids!);

        var remove = await client.DeleteAsync($"/api/favorites/{OfferId}");

        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<int>>("/api/favorites/ids"))!);
    }

    [Fact]
    public async Task FavoritesAreSeparatePerUser()
    {
        var first = await CreateLoggedInClientAsync("pierwszy@example.com");
        var second = await CreateLoggedInClientAsync("drugi@example.com");

        await first.PutAsync($"/api/favorites/{OfferId}", null);

        Assert.Empty((await second.GetFromJsonAsync<List<int>>("/api/favorites/ids"))!);
    }

    [Fact]
    public async Task AddMissingOffer_ReturnsNotFound()
    {
        var client = await CreateLoggedInClientAsync("brakoferty@example.com");

        var response = await client.PutAsync("/api/favorites/999999", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
