using Microsoft.AspNetCore.Identity;

namespace RynekIT.Infrastructure.Identity;

public sealed class PolishIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() =>
        Error(nameof(DefaultError), "Wystąpił nieznany błąd. Spróbuj ponownie.");

    public override IdentityError DuplicateEmail(string email) =>
        Error(nameof(DuplicateEmail), $"Konto z adresem {email} już istnieje.");

    public override IdentityError DuplicateUserName(string userName) =>
        Error(nameof(DuplicateUserName), $"Konto z adresem {userName} już istnieje.");

    public override IdentityError InvalidEmail(string? email) =>
        Error(nameof(InvalidEmail), "Podaj poprawny adres e-mail.");

    public override IdentityError InvalidUserName(string? userName) =>
        Error(nameof(InvalidUserName), "Podaj poprawny adres e-mail.");

    public override IdentityError PasswordTooShort(int length) =>
        Error(nameof(PasswordTooShort), $"Hasło musi mieć co najmniej {length} znaków.");

    public override IdentityError PasswordRequiresDigit() =>
        Error(nameof(PasswordRequiresDigit), "Hasło musi zawierać cyfrę.");

    public override IdentityError PasswordRequiresLower() =>
        Error(nameof(PasswordRequiresLower), "Hasło musi zawierać małą literę.");

    public override IdentityError PasswordRequiresUpper() =>
        Error(nameof(PasswordRequiresUpper), "Hasło musi zawierać wielką literę.");

    private static IdentityError Error(string code, string description) =>
        new() { Code = code, Description = description };
}
