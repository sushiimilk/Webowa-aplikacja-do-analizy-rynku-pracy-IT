using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace RynekIT.Api.IntegrationTests.Auth;

public class AuthEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Haslo1234";

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email, string password = Password) =>
        client.PostAsJsonAsync("/api/auth/register", new { email, password });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    private sealed record UserInfoResponse(string Email);

    [Fact]
    public async Task Register_SignsUserIn()
    {
        var client = factory.CreateHttpsClient();

        var register = await RegisterAsync(client, "nowy@example.com");
        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal("nowy@example.com", (await me.Content.ReadFromJsonAsync<UserInfoResponse>())!.Email);
    }

    [Fact]
    public async Task Me_WithoutLogin_ReturnsUnauthorized()
    {
        var client = factory.CreateHttpsClient();

        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Logout_SignsUserOut()
    {
        var client = factory.CreateHttpsClient();
        await RegisterAsync(client, "wyloguj@example.com");

        var logout = await client.PostAsync("/api/auth/logout", null);
        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_SignsUserIn()
    {
        await RegisterAsync(factory.CreateHttpsClient(), "login@example.com");
        var client = factory.CreateHttpsClient();

        var login = await LoginAsync(client, "login@example.com", Password);
        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        await RegisterAsync(factory.CreateHttpsClient(), "zlehaslo@example.com");
        var client = factory.CreateHttpsClient();

        var login = await LoginAsync(client, "zlehaslo@example.com", "Inne12345");

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        var problem = await login.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Nieprawidłowy e-mail lub hasło.", problem!.Detail);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsSameErrorAsWrongPassword()
    {
        var client = factory.CreateHttpsClient();

        var login = await LoginAsync(client, "nieistnieje@example.com", Password);

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        var problem = await login.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Nieprawidłowy e-mail lub hasło.", problem!.Detail);
    }

    [Fact]
    public async Task Login_AfterFiveWrongPasswords_LocksAccount()
    {
        await RegisterAsync(factory.CreateHttpsClient(), "blokada@example.com");
        var client = factory.CreateHttpsClient();

        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, "blokada@example.com", "Inne12345")).StatusCode);
        }

        var fifth = await LoginAsync(client, "blokada@example.com", "Inne12345");
        var correct = await LoginAsync(client, "blokada@example.com", Password);

        Assert.Equal(HttpStatusCode.TooManyRequests, fifth.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, correct.StatusCode);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsPolishValidationError()
    {
        await RegisterAsync(factory.CreateHttpsClient(), "duplikat@example.com");

        var response = await RegisterAsync(factory.CreateHttpsClient(), "duplikat@example.com");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal(["Konto z adresem duplikat@example.com już istnieje."], problem!.Errors["DuplicateUserName"]);
    }

    [Theory]
    [InlineData("krotk1A", "PasswordTooShort")]
    [InlineData("bezcyfryAA", "PasswordRequiresDigit")]
    [InlineData("BEZMALYCH1", "PasswordRequiresLower")]
    [InlineData("bezwielkich1", "PasswordRequiresUpper")]
    public async Task Register_WeakPassword_ReturnsValidationError(string password, string expectedCode)
    {
        var response = await RegisterAsync(factory.CreateHttpsClient(), $"{expectedCode}@example.com", password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(expectedCode, problem!.Errors.Keys);
    }

    [Fact]
    public async Task Register_MissingPassword_ReturnsBadRequest()
    {
        var response = await factory.CreateHttpsClient().PostAsJsonAsync("/api/auth/register", new { email = "brak@example.com" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
