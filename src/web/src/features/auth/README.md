# features/auth – logowanie i rejestracja

Strony `/logowanie` i `/rejestracja` oraz menu użytkownika w navbarze. Backend: `Api/Endpoints/AuthEndpoints.cs` (opis w jego README).

Zalogowanie to ciasteczko `HttpOnly` ustawiane przez backend – front go nie widzi i nigdzie nie przechowuje tokenu. Przeglądarka sama dołącza ciasteczko do zapytań `/api/...`, bo front i API są pod tym samym adresem.

| Plik | Co robi |
|---|---|
| `types.ts` | `User`, dane formularzy (`LoginData`, `RegisterData`) i `AuthState` – to, co daje `useAuth()` |
| `api/` | `login`, `register`, `logout`, `getMe` – `POST/GET /api/auth/...`. `getMe` zwraca `null`, gdy nikt nie jest zalogowany (401) |
| `components/AuthProvider.tsx` | Trzyma zalogowanego użytkownika dla całej aplikacji. Na starcie pyta `GET /api/auth/me`, więc po odświeżeniu strony użytkownik zostaje zalogowany. Opakowuje router w `app/App.tsx` |
| `components/auth-context.ts` | Sam kontekst React (osobny plik, bo plik z komponentem może eksportować tylko komponenty – reguła `react-refresh`) |
| `hooks/use-auth.ts` | `useAuth()` → `{ user, status, login, register, logout }`. `status: 'loading'` do czasu odpowiedzi z `/me` |
| `components/LoginPage.tsx` | Formularz logowania z „Zapamiętaj mnie” (ciasteczko przeżywa zamknięcie przeglądarki) |
| `components/RegisterPage.tsx` | Formularz rejestracji z powtórzeniem hasła. Po sukcesie użytkownik jest od razu zalogowany |
| `components/FormErrors.tsx` | Lista błędów z backendu (`ApiError.messages`) albo z walidacji w przeglądarce |
| `components/UserMenu.tsx` | Prawa strona navbaru: „Zaloguj” / „Załóż konto” albo e-mail i „Wyloguj” |
| `utils/return-path.ts` | Parametr `?powrot=` – po zalogowaniu wracamy na stronę, z której użytkownik przyszedł. Przyjmujemy tylko ścieżki z tej aplikacji (`/...`), żeby link nie mógł przekierować na obcą stronę |
| `utils/error-messages.ts` | Komunikaty z `ApiError` albo tekst zastępczy |

## Jak użyć w innej funkcji

```tsx
const { user } = useAuth();
if (!user) return <Link to="/logowanie">Zaloguj się</Link>;
```

Wymagania co do hasła sprawdza backend (polskie komunikaty z `PolishIdentityErrorDescriber`). Front sprawdza tylko podstawy (wymagane pola, min. 8 znaków, powtórzone hasło), żeby nie wysyłać oczywiście błędnych danych.
