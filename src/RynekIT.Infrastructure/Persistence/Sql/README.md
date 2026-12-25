# Persistence/Sql – skrypty SQL używane przez migracje

Procedury składowane, widoki i inne długie skrypty, które migracje tworzą w bazie. Pliki są osadzone w assembly (`EmbeddedResource`) i ładowane przez `SqlScripts.Load(...)`.

## Zasady

- **Pliku wypchniętego do repo nie zmieniamy.** Zmiana procedury to nowy plik z kolejnym numerem wersji (`usp_X.v3.sql`) i nowa migracja: `Up()` ładuje nową wersję, `Down()` poprzednią.
- Plik zawiera dokładnie jedną instrukcję `CREATE OR ALTER ...`, bez `GO`.
- Nazwę pliku dodaj jako stałą w `SqlScripts`.

## Pliki

| Plik | Co robi | Migracja |
|---|---|---|
| `usp_ProcessRawOffers.v1.sql` | ETL `stg.RawOffers` → `Offers`/`Skills` (tagi bez aliasów) | `AddProcessRawOffersProcedure` (Down dla `AddSkillCategoryAndAliases`) |
| `usp_ProcessRawOffers.v2.sql` | ETL z zamianą aliasów na skill docelowy i scalaniem duplikatów | `AddSkillCategoryAndAliases` |
| `usp_ProcessRawOffers.v3.sql` | ETL dla Remote OK i SOLID.Jobs: tryb pracy z SOLID, stawka UoP (a gdy jej nie ma, B2B), wynagrodzenie UoP przeliczone na PLN miesięcznie (`...Normalized`), kwoty poza 1000–200 000 zł/mies. pomijane w normalizacji | `AddSolidJobsToEtl` (Down dla `AddNoFluffJobsToEtl`) |
| `usp_ProcessRawOffers.v4.sql` | Jak v3, plus No Fluff Jobs (stawka `permanent` = UoP, technologie z `tiles`), kurs EUR i kursy NBP z 01.12.2026, oznaczanie pominiętych wierszy stagingu jako przetworzonych, usuwanie ofert NFJ, których nie było w dwóch ostatnich pełnych pobraniach z `stg.ScrapeRuns` (warunek 4 zgody NFJ), razem z ich wierszami w stagingu; pomijanie JSON-a, który nie jest obiektem | `AddNoFluffJobsToEtl` (Down dla `AddOfferSalaries`) |
| `usp_ProcessRawOffers.v5.sql` | Jak v4, plus stawki dla każdego rodzaju umowy w `dbo.OfferSalaries` (SOLID: `salary` i `secondarySalary`; NFJ: `salary.type`; Remote OK: rodzaj nieznany), przeliczone na PLN miesięcznie dla wszystkich rodzajów. Kolumny `Salary*` w `Offers` bez zmian | `AddOfferSalaries` (Down dla `NfjMaxAgeInEtl`) |
| `usp_ProcessRawOffers.v6.sql` | Jak v5, plus limit 72 h dla ofert NFJ: oferta, której żaden przebieg scrapera (także niepełny) nie widział od 72 h, jest usuwana, nawet gdy w `stg.ScrapeRuns` nie ma dwóch pełnych pobrań albo NFJ blokuje scraper. Wiersze stagingu odświeżone przez scraper w trakcie ETL zostają z `ProcessedAt = NULL` i przetworzy je następne uruchomienie | `NfjMaxAgeInEtl` (Down dla `SalaryStatsByContract`) |
| `usp_ProcessRawOffers.v7.sql` | Jak v6, ale `...Normalized` w `Offers` tylko dla UoP: Remote OK (rodzaj umowy nieznany) nie wchodzi już do mediany UoP; jego stawka w PLN zostaje w `OfferSalaries` | `SalaryStatsByContract` (Down dla `AddOfferSeniorityEtlV8`) |
| `usp_ProcessRawOffers.v8.sql` | Jak v7, plus poziom stanowiska w `Offers.Seniority` (NFJ: `seniority`, SOLID: `experienceLevel`); oferta NFJ z ukrytą pensją dostaje w `OfferSalaries` wiersz z rodzajem umowy, ale bez kwot | `AddOfferSeniorityEtlV8` |
| `vw_SalaryStatsByContract.sql` | Widok: liczba stawek, mediana i kwartyle wynagrodzeń osobno dla UoP i B2B w PLN miesięcznie, z `OfferSalaries` (bez Remote OK, zleceń i staży) | `SalaryStatsByContract` |
| `usp_MergeSkillAliases.sql` | Przepina oferty i CV z duplikatów (skill o nazwie będącej aliasem) na skill docelowy i usuwa duplikaty | `AddSkillCategoryAndAliases` (Down dla `FixMergeSkillAliasesChains`) |
| `usp_MergeSkillAliases.v2.sql` | Jak wyżej, ale łańcuchy aliasów (alias → skill, który sam jest duplikatem) rozwiązuje do skilla końcowego, a przy cyklu aliasów kończy się błędem zamiast usuwać powiązania | `FixMergeSkillAliasesChains` |

Plik `usp_MergeSkillAliases.sql` nie ma numeru wersji, bo powstał przed tą zasadą. Traktujemy go jako v1.
