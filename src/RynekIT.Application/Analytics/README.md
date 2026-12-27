# Application/Analytics – statystyki rynku

Przypadki użycia dla strony `/statystyki` we frontendzie.

| Folder | Co robi | Endpoint |
|---|---|---|
| `GetMarketSummary/` | Liczba ofert, udział ofert zdalnych, mediana wynagrodzeń | `GET /api/analytics/summary?skill=java` |
| `GetSkillDemand/` | Najpopularniejsze technologie: w ilu ofertach występują i jaki to udział | `GET /api/analytics/skills?top=15` |
| `GetSalaryStatsByContract/` | Liczba stawek, mediana i kwartyle wynagrodzeń osobno dla UoP i B2B | `GET /api/analytics/salaries/contracts?skill=java` |

## Jak liczymy

- **Udział ofert zdalnych:** oferty z `WorkMode = Remote` podzielone przez wszystkie oferty. Przy pustej bazie `0`.
- **Mediana wynagrodzeń:** w PLN miesięcznie, z `SalaryMinNormalized`/`SalaryMaxNormalized`, które wypełnia ETL (przeliczenie walut i okresów opisuje `docs/schemat-bazy.md`). Bierzemy środek widełek `(min + max) / 2`; gdy oferta podaje tylko jedną granicę, bierzemy ją. Oferty bez kwot znormalizowanych (brak wynagrodzenia, stawka B2B, kwota spoza zakresu, od ETL v7 także Remote OK) pomijamy, więc to w praktyce mediana UoP.
- **Statystyki osobno dla UoP i B2B:** gotowe w bazie w widoku `dbo.vw_SalaryStatsByContract` (liczba stawek, mediana, dolny i górny kwartyl w PLN miesięcznie; opis w `docs/schemat-bazy.md`). Endpoint czyta widok przez encję bez klucza (`SalaryStatsByContract`, `ToView`) i zawsze zwraca dwa elementy w kolejności `Permanent`, `B2B`. Gdy w widoku brakuje wiersza, zwraca `offerCount = 0` i kwoty `null`.
- **Filtr po technologii:** opcjonalny parametr `skill` zawęża wskaźniki i wynagrodzenia do ofert z daną technologią (kategoria `Technology`, wielkość liter bez znaczenia, bez rozwijania aliasów). Nieznana technologia daje zera i kwoty `null`. Widok nie zna technologii, więc z filtrem `GetSalaryStatsByContractHandler` liczy medianę i kwartyle sam, tą samą metodą co widok (`PERCENTILE_CONT`, czyli interpolacja liniowa). Zmieniając sposób liczenia, trzeba poprawić oba miejsca.
- **Popularność technologii:** liczymy tylko skille z kategorią `Technology`. Kategorie `Role` i `Level` to tagi typu `dev` czy `senior`, a w `Other` trafiają głównie branże i inne tagi niebędące technologiami (np. `digital nomad`, `medical`, `finance`). Technologia, której brakuje w statystykach, musi zostać dopisana do słownika migracją (patrz `docs/schemat-bazy.md`). `top` jest ograniczony do 1–200.
