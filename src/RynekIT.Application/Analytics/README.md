# Application/Analytics – statystyki rynku

Przypadki użycia dla strony `/statystyki` we frontendzie.

| Folder | Co robi | Endpoint |
|---|---|---|
| `GetMarketSummary/` | Liczba ofert, udział ofert zdalnych, mediana wynagrodzeń | `GET /api/analytics/summary` |
| `GetSkillDemand/` | Najpopularniejsze technologie: w ilu ofertach występują i jaki to udział | `GET /api/analytics/skills?top=15` |

## Jak liczymy

- **Udział ofert zdalnych:** oferty z `WorkMode = Remote` podzielone przez wszystkie oferty. Przy pustej bazie `0`. Dopóki jedynym źródłem jest Remote OK, wynik to zawsze 100%, bo ETL zapisuje każdej ofercie `Remote`. Wskaźnik zacznie coś mówić po dodaniu kolejnego źródła.
- **Mediana wynagrodzeń:** z środka widełek `(min + max) / 2`; gdy oferta podaje tylko jedną granicę, bierzemy ją. Liczymy tylko oferty w `USD` za rok, bo tylko takie zapisuje dziś ETL. Gdy dojdą inne waluty, trzeba przejść na `SalaryMinNormalized`/`SalaryMaxNormalized`.
- **Popularność technologii:** liczymy tylko skille z kategorią `Technology`. Kategorie `Role` i `Level` to tagi typu `dev` czy `senior`, a w `Other` trafiają głównie branże i inne tagi niebędące technologiami (np. `digital nomad`, `medical`, `finance`). Technologia, której brakuje w statystykach, musi zostać dopisana do słownika migracją (patrz `docs/schemat-bazy.md`). `top` jest ograniczony do 1–50.
