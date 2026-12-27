# Api/Endpoints – adresy HTTP

Każdy plik grupuje endpointy jednego tematu i jest *metodą rozszerzającą*, którą wywołuje `Program.cs`.

| Plik | Adresy |
|---|---|
| `HealthEndpoints.cs` | `GET /api/health` – czy backend działa |
| `OffersEndpoints.cs` | `GET /api/offers` – wyszukiwarka ofert |
| `AnalyticsEndpoints.cs` | `GET /api/analytics/summary` – wskaźniki rynku, `GET /api/analytics/salaries/contracts` – wynagrodzenia UoP i B2B (oba z opcjonalnym `?skill=`), `GET /api/analytics/skills` – popularność technologii |
| `AuthEndpoints.cs` | `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/auth/me` – konta użytkowników (szczegóły niżej) |
| `FavoritesEndpoints.cs` | `GET /api/favorites`, `GET /api/favorites/ids`, `PUT /api/favorites/{offerId}`, `DELETE /api/favorites/{offerId}` – ulubione oferty, tylko dla zalogowanych (`401` bez logowania; szczegóły: `Application/Favorites/README.md`) |
| `CvEndpoints.cs` | `POST /api/cv/analyze` – analiza CV (plik w `multipart/form-data`, pole `file`, opcjonalnie `level`: `Junior`, `Mid`, `Senior`) |

## Logowanie (`AuthEndpoints.cs`)

Cienka warstwa na `UserManager` / `SignInManager` z ASP.NET Core Identity (konfiguracja: `Infrastructure/Identity/README.md`). Ciało zapytań to JSON.

| Adres | Wejście | Odpowiedź |
|---|---|---|
| `POST /register` | `{ email, password }` | `200 { email }` i od razu zalogowany; `400` z błędami walidacji (`errors`, po polsku) |
| `POST /login` | `{ email, password, rememberMe }` | `200 { email }`; `401` „Nieprawidłowy e-mail lub hasło.”; `429` po 5 błędnych próbach (blokada na 5 min) |
| `POST /logout` | – | `204`, usuwa ciasteczko |
| `GET /me` | – | `200 { email }` zalogowanego; `401`, gdy nikt nie jest zalogowany |

Brak e-maila albo hasła w zapytaniu → `400` „Podaj e-mail i hasło.”.

Przy błędnym logowaniu nie mówimy, czy konto istnieje – inaczej dałoby się sprawdzać, kto ma konto.

Endpoint wymagający zalogowania: `.RequireAuthorization()`. W przypadku użycia id użytkownika bierzemy z `ICurrentUser` (Application nie zna `HttpContext`).

## Jak dodać endpoint do istniejącej grupy

W `OffersEndpoints.cs`:

```csharp
group.MapGet("/{id:int}", GetOfferById).WithName("GetOfferById");
```

i prywatna metoda, która tylko woła handler z Application i zwraca `TypedResults.Ok(...)` albo `TypedResults.NotFound()`.

## Jak dodać nową grupę

1. Utwórz np. `CompaniesEndpoints.cs` – statyczna klasa z metodą `MapCompaniesEndpoints` (wzór: `FavoritesEndpoints.cs`).
2. W `Program.cs` dopisz `app.MapCompaniesEndpoints();`.
3. Cała grupa tylko dla zalogowanych: `app.MapGroup(...).RequireAuthorization()`.

Nazwa klasy musi kończyć się na `Endpoints`, a klasa musi być `static` – pilnują tego testy architektury.
