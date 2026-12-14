using Microsoft.AspNetCore.Identity;
using RynekIT.Infrastructure.Identity;

namespace RynekIT.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", Register).WithName("Register");
        group.MapPost("/login", Login).WithName("Login");
        group.MapPost("/logout", Logout).WithName("Logout");
        group.MapGet("/me", GetMe).WithName("GetMe").RequireAuthorization();

        return app;
    }

    private static async Task<IResult> Register(
        RegisterRequest request,
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return TypedResults.Problem("Podaj e-mail i hasło.", statusCode: StatusCodes.Status400BadRequest);
        }

        var email = request.Email.Trim();
        var user = new AppUser { UserName = email, Email = email };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

            return TypedResults.ValidationProblem(errors, "Nie udało się założyć konta.");
        }

        await signInManager.SignInAsync(user, isPersistent: false);

        return TypedResults.Ok(new UserInfo(email));
    }

    private static async Task<IResult> Login(LoginRequest request, SignInManager<AppUser> signInManager)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return TypedResults.Problem("Podaj e-mail i hasło.", statusCode: StatusCodes.Status400BadRequest);
        }

        var email = request.Email.Trim();
        var result = await signInManager.PasswordSignInAsync(email, request.Password, request.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return TypedResults.Ok(new UserInfo(email));
        }

        if (result.IsLockedOut)
        {
            return TypedResults.Problem(
                "Za dużo nieudanych prób. Spróbuj ponownie za kilka minut.",
                statusCode: StatusCodes.Status429TooManyRequests);
        }

        return TypedResults.Problem("Nieprawidłowy e-mail lub hasło.", statusCode: StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> Logout(SignInManager<AppUser> signInManager)
    {
        await signInManager.SignOutAsync();

        return TypedResults.NoContent();
    }

    private static async Task<IResult> GetMe(HttpContext context, UserManager<AppUser> userManager)
    {
        var user = await userManager.GetUserAsync(context.User);
        if (user?.Email is null)
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(new UserInfo(user.Email));
    }
}

public sealed record RegisterRequest(string? Email, string? Password);

public sealed record LoginRequest(string? Email, string? Password, bool RememberMe = false);

public sealed record UserInfo(string Email);
