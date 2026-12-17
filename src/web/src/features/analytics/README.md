# features/analytics – statystyki rynku

Strona `/statystyki`. Dane pochodzą z backendu – sposób liczenia wskaźników opisuje `Application/Analytics/README.md`.

| Plik | Co robi |
|---|---|
| `types.ts` | `MarketSummary` (liczba ofert, % zdalnych, mediana płac), `SkillDemand` (popularność technologii) |
| `api/get-market-summary.ts` | `getMarketSummary()` – `GET /api/analytics/summary` |
| `api/get-skill-demand.ts` | `getSkillDemand(top)` – `GET /api/analytics/skills?top=` |
| `utils/skill-top.ts` | Dostępne warianty „Top N” (10/15/30/50, domyślnie 15 jak w backendzie) i odczyt z adresu URL |
| `components/AnalyticsPage.tsx` | Strona: dwie niezależne sekcje, każda z własnym ładowaniem i błędem. Liczba technologii jest w adresie (`/statystyki?top=30`), tak jak filtry ofert |
| `components/SkillTopSelect.tsx` | Wybór, ile technologii pokazać |
| `components/SummaryTiles.tsx` | Kafelki ze wskaźnikami |
| `components/SkillDemandChart.tsx` | Wykres słupkowy w samym CSS |
