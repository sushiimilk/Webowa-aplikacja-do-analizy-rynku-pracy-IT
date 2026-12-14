# Infrastructure/Identity – konta użytkowników

Logowanie e-mailem i hasłem obsługuje gotowy mechanizm Microsoftu: **ASP.NET Core Identity**. Sam tworzy tabele (`AspNetUsers`, `AspNetRoles`...), haszuje hasła i sprawdza logowanie. My nie przechowujemy haseł sami.

| Plik | Co to |
|---|---|
| `AppUser.cs` | Nasz użytkownik. Dziedziczy po `IdentityUser` (ma już e-mail, hash hasła itp.) |
| `PolishIdentityErrorDescriber.cs` | Polskie komunikaty błędów Identity (zajęty e-mail, za słabe hasło...), które trafiają do użytkownika |
| `CurrentUser.cs` | Implementacja `ICurrentUser` z Application: id zalogowanego użytkownika z bieżącego zapytania HTTP |

Konfiguracja jest w `DependencyInjection.cs` (`AddIdentityAuthentication`):

- login to adres e-mail (`UserName = Email`), e-mail musi być unikalny, konto działa od razu – bez potwierdzania maila (nie mamy serwera poczty),
- hasło: min. 8 znaków, cyfra, mała i wielka litera,
- 5 błędnych haseł z rzędu blokuje konto na 5 minut,
- zalogowanie = ciasteczko `RynekIT.Auth`: `HttpOnly` (JavaScript go nie odczyta), `Secure` (tylko HTTPS), `SameSite=Strict` (przeglądarka nie wyśle go z cudzej strony – to ochrona przed CSRF), ważne 7 dni od ostatniej aktywności,
- niezalogowane zapytanie do chronionego endpointu dostaje `401` (a nie przekierowanie na stronę logowania, jak w klasycznym MVC).

Endpointy logowania: `Api/Endpoints/AuthEndpoints.cs`.

Jeśli użytkownik ma mieć dodatkowe pole (np. imię), dodaj je w `AppUser` i zrób migrację.

Dlaczego nie w Domain? Bo `IdentityUser` pochodzi z biblioteki ASP.NET, a Domain nie może zależeć od frameworków. Encje w Domain trzymają tylko `UserId`, a przypadki użycia w Application pytają o zalogowanego użytkownika przez `ICurrentUser`.
