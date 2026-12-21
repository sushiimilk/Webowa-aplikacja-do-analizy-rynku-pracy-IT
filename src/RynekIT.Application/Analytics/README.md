# Application/Analytics – statystyki rynku

Przypadki użycia dla strony `/statystyki` we frontendzie.

| Folder | Co robi | Endpoint |
|---|---|---|
| `GetMarketSummary/` | Liczba ofert, udział ofert zdalnych, mediana wynagrodzeń | `GET /api/analytics/summary` |
| `GetSkillDemand/` | Najpopularniejsze technologie: w ilu ofertach występują i jaki to udział | `GET /api/analytics/skills?top=15` |

## Jak liczymy

- **Udział ofert zdalnych:** oferty z `WorkMode = Remote` podzielone przez wszystkie oferty. Przy pustej bazie `0`.
- **Mediana wynagrodzeń:** w PLN miesięcznie, z `SalaryMinNormalized`/`SalaryMaxNormalized`, które wypełnia ETL (przeliczenie walut i okresów opisuje `docs/schemat-bazy.md`). Bierzemy środek widełek `(min + max) / 2`; gdy oferta podaje tylko jedną granicę, bierzemy ją. Oferty bez kwot znormalizowanych (brak wynagrodzenia, stawka B2B, kwota spoza zakresu, od ETL v7 także Remote OK) pomijamy, więc to w praktyce mediana UoP.
- **Statystyki osobno dla UoP i B2B:** gotowe w bazie w widoku `dbo.vw_SalaryStatsByContract` (liczba stawek, mediana, dolny i górny kwartyl w PLN miesięcznie; opis w `docs/schemat-bazy.md`). Do podpięcia w API i na stronie `/statystyki`.
- **Popularność technologii:** liczymy tylko skille z kategorią `Technology`. Kategorie `Role` i `Level` to tagi typu `dev` czy `senior`, a w `Other` trafiają głównie branże i inne tagi niebędące technologiami (np. `digital nomad`, `medical`, `finance`). Technologia, której brakuje w statystykach, musi zostać dopisana do słownika migracją (patrz `docs/schemat-bazy.md`). `top` jest ograniczony do 1–50.
