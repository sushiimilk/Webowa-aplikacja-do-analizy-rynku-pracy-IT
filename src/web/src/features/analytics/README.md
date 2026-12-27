# features/analytics – statystyki rynku

Strona `/statystyki`. Dane pochodzą z backendu – sposób liczenia wskaźników opisuje `Application/Analytics/README.md`.

| Plik | Co robi |
|---|---|
| `types.ts` | `MarketSummary` (liczba ofert, % zdalnych, mediana płac), `SkillDemand` (popularność technologii), `ContractSalaryStats` (kwartyle płac dla UoP i B2B) |
| `api/get-market-summary.ts` | `getMarketSummary(skill)` – `GET /api/analytics/summary?skill=` |
| `api/get-salary-stats-by-contract.ts` | `getSalaryStatsByContract(skill)` – `GET /api/analytics/salaries/contracts?skill=` |
| `api/get-skill-demand.ts` | `getSkillDemand(top)` – `GET /api/analytics/skills?top=` |
| `utils/skill-top.ts` | Dostępne warianty „Top N” (10/15/30/50, domyślnie 15 jak w backendzie) i odczyt z adresu URL |
| `utils/skill-filter.ts` | Odczyt wybranej technologii z adresu URL |
| `components/AnalyticsPage.tsx` | Strona: trzy niezależne sekcje, każda z własnym ładowaniem i błędem. Liczba technologii i wybrana technologia są w adresie (`/statystyki?skill=java&top=30`), tak jak filtry ofert. Technologia zawęża kafelki i wynagrodzenia, a ranking technologii zawsze obejmuje cały rynek |
| `components/SkillFilterSelect.tsx` | Wybór technologii, z liczbą ofert przy każdej |
| `components/SkillTopSelect.tsx` | Wybór, ile technologii pokazać |
| `components/SummaryTiles.tsx` | Kafelki ze wskaźnikami |
| `components/ContractSalaryChart.tsx` | Karty UoP i B2B: mediana, liczba ofert i pasek od dolnego do górnego kwartyla na wspólnej skali. Poniżej 20 ofert pokazuje ostrzeżenie o małej liczbie danych |
| `components/SkillDemandChart.tsx` | Wykres słupkowy w samym CSS |
