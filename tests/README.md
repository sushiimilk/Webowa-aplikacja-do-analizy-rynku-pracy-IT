# tests – testy backendu (.NET)

| Projekt | Co testuje |
|---|---|
| `RynekIT.Application.UnitTests` | Logikę przypadków użycia (handlery), na bazie w pamięci – bez SQL Servera |
| `RynekIT.ArchitectureTests` | Czy kod trzyma się zasad Clean Architecture (kto od kogo może zależeć) |
| `RynekIT.Api.IntegrationTests` | Całe API przez HTTP (`WebApplicationFactory`): routing, logowanie, ciasteczka, kody odpowiedzi. Baza w pamięci zamiast SQL Servera (`ApiFactory.cs`) |
| `RynekIT.Infrastructure.IntegrationTests` | Migracje i procedurę ETL (`stg.usp_ProcessRawOffers`) na prawdziwym SQL Serverze: przeliczanie stawek, usuwanie ofert No Fluff Jobs, aliasy technologii, pomijanie błędnych wierszy |

Testy ETL same uruchamiają SQL Server w kontenerze (Testcontainers) i usuwają go po zakończeniu. **Wymagają włączonego Dockera**, ale nie ruszają lokalnej bazy z `docker-compose.yml` i nie potrzebują `.env`. Kontener startuje ok. 20 sekund.

## Uruchamianie

```bash
dotnet test                       # wszystkie testy z katalogu głównego (z włączonym Dockerem)
dotnet test tests/RynekIT.Application.UnitTests      # tylko wybrany projekt, bez Dockera
```

albo w Visual Studio: *Test → Test Explorer*.

## Nazewnictwo testów

`Metoda_Warunek_OczekiwanyWynik` albo opisowo: `Phrase_FiltersByTitle`, `Paging_ReturnsRequestedPageAndTotalCount`. Ktoś czytający nazwę ma wiedzieć, co poszło nie tak, bez otwierania kodu.

Testy frontendu i scrapera są przy swoich projektach (`src/web`, `src/scraper/tests`).
