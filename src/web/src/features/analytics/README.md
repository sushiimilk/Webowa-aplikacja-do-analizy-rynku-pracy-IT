# features/analytics – statystyki rynku

Strona `/statystyki`. Dane pochodzą z backendu – sposób liczenia wskaźników opisuje `Application/Analytics/README.md`.

| Plik | Co robi |
|---|---|
| `types.ts` | `MarketSummary` (liczba ofert, % zdalnych, mediana płac), `SkillDemand` (popularność technologii) |
| `api/get-market-summary.ts` | `getMarketSummary()` – `GET /api/analytics/summary` |
| `api/get-skill-demand.ts` | `getSkillDemand()` – `GET /api/analytics/skills` |
| `components/AnalyticsPage.tsx` | Strona: dwie niezależne sekcje, każda z własnym ładowaniem i błędem |
| `components/SummaryTiles.tsx` | Kafelki ze wskaźnikami |
| `components/SkillDemandChart.tsx` | Wykres słupkowy w samym CSS |
