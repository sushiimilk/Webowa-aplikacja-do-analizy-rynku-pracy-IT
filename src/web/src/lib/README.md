# web/src/lib – narzędzia

Kod pomocniczy bez wyglądu, używany przez całą aplikację.

| Plik | Co to |
|---|---|
| `api-client.ts` | `apiGet<T>(path, params)`, `apiPost<T>(path, body)`, `apiPut<T>(path)` i `apiDelete<T>(path)` – jedno miejsce, które woła backend. Dokleja `/api/`, buduje parametry zapytania. `apiPost` wysyła `FormData` bez zmian (pliki), a zwykły obiekt jako JSON. Pusta odpowiedź (np. `204`) daje `undefined`. Gdy backend zwróci błąd, rzuca `ApiError`: `detail` to komunikat z ProblemDetails, `errors` to błędy walidacji pól (`ValidationProblem`), a `messages` – wszystkie komunikaty dla użytkownika w jednej liście |
| `use-async.ts` | Hook `useAsync` – pobiera dane i zwraca stan: `loading` / `error` / `success` |
| `format.ts` | Formatowanie po polsku: `formatNumber` (1 243), `formatPercent` (62%), `formatMoney` (95 000 USD), `capitalize` (python → Python) |
| `offer-sources.ts` | `offerSourceLabel(source)` – nazwa źródła do wyświetlenia (`remoteok` → „Remote OK”). Nowe źródło w scraperze = nowy wpis tutaj |
| `salary.ts` | Typ stawki (`OfferSalary`), polskie skróty umów (UoP, B2B, Zlecenie, Staż), kolejność (najpierw UoP), widełki z walutą i okresem, odczyt typu umowy z adresu URL |
| `fake-request.ts` | `fakeRequest(data, ms)` – udaje zapytanie do backendu (mocki w `features/*/api/mock-data.ts`) |

Jeśli kiedyś trzeba będzie dodać np. token logowania do każdego zapytania – zmienia się tylko `api-client.ts`.
