using RynekIT.Application.Abstractions;

namespace RynekIT.Application.Favorites;

internal static class CurrentUserExtensions
{
    public static string RequireUserId(this ICurrentUser currentUser) =>
        currentUser.UserId ?? throw new InvalidOperationException("Ulubione wymagają zalogowanego użytkownika.");
}
