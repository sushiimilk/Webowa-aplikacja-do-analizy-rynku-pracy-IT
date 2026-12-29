# Schemat bazy danych RynekIT

Diagram aktualny dla migracji `AddOfferSeniorityEtlV8`. Tabele ASP.NET Core Identity pominięte, poza `AspNetUsers`.

```mermaid
erDiagram
    Companies ||--o{ Offers : "publikuje"
    Offers ||--o{ OfferSkills : "wymaga"
    Offers ||--o{ OfferSalaries : "ma stawki"
    Skills ||--o{ OfferSkills : ""
    Skills ||--o{ SkillAliases : "ma warianty zapisu"
    AspNetUsers ||--o{ Cvs : "wgrywa"
    Cvs ||--o{ CvSkills : "zawiera"
    Skills ||--o{ CvSkills : ""
    AspNetUsers ||--o{ FavoriteOffers : "zapisuje"
    Offers ||--o{ FavoriteOffers : ""
    RawOffers }o..o| Offers : "ETL po (Source, SourceOfferId)"

    Companies {
        int Id PK
        nvarchar Name UK
    }
    Offers {
        int Id PK
        int CompanyId FK
        nvarchar Source UK "razem z SourceOfferId"
        nvarchar SourceOfferId UK
        nvarchar SourceUrl
        nvarchar Title
        nvarchar Description "NULL"
        nvarchar Location "NULL"
        nvarchar WorkMode "Remote / Hybrid / Onsite, NULL"
        nvarchar Seniority "Intern / Junior / Mid / Senior / Lead, NULL"
        decimal SalaryMin "NULL = brak widełek"
        decimal SalaryMax "NULL = brak widełek"
        nchar SalaryCurrency "ISO 4217, NULL"
        nvarchar SalaryPeriod "Hour / Month / Year, NULL"
        decimal SalaryMinNormalized "NULL"
        decimal SalaryMaxNormalized "NULL"
        datetime2 PublishedAt "NULL"
        datetime2 FetchedAt
    }
    OfferSalaries {
        int Id PK
        int OfferId FK "UK razem z EmploymentType"
        nvarchar EmploymentType "Permanent / B2B / Mandate / Internship, NULL = nieznany"
        decimal SalaryMin "NULL"
        decimal SalaryMax "NULL"
        nchar SalaryCurrency "ISO 4217, NULL"
        nvarchar SalaryPeriod "Hour / Month / Year, NULL"
        decimal SalaryMinNormalized "PLN/mies., NULL"
        decimal SalaryMaxNormalized "PLN/mies., NULL"
    }
    Skills {
        int Id PK
        nvarchar Name UK
        nvarchar Category "Other / Technology / Role / Level"
    }
    SkillAliases {
        int Id PK
        nvarchar Alias UK "np. node.js, k8s"
        int SkillId FK "skill docelowy"
    }
    OfferSkills {
        int OfferId PK, FK
        int SkillId PK, FK
    }
    AspNetUsers {
        nvarchar Id PK
        nvarchar UserName
        nvarchar Email
        nvarchar PasswordHash
    }
    Cvs {
        int Id PK
        nvarchar UserId FK
        nvarchar FileName
        datetime2 UploadedAt
    }
    CvSkills {
        int CvId PK, FK
        int SkillId PK, FK
    }
    FavoriteOffers {
        nvarchar UserId PK, FK
        int OfferId PK, FK
        datetime2 CreatedAt
    }
    RawOffers["stg.RawOffers"] {
        bigint Id PK
        nvarchar Source UK "razem z SourceOfferId"
        nvarchar SourceOfferId UK
        nvarchar SourceUrl
        nvarchar RawJson "surowa odpowiedź API"
        datetime2 FetchedAt
        datetime2 ProcessedAt "NULL = nieprzetworzona"
    }
    ScrapeRuns["stg.ScrapeRuns"] {
        int Id PK
        nvarchar Source
        datetime2 StartedAt
        datetime2 FinishedAt "NULL"
        int OfferCount "NULL"
        bit Completed "1 = pelne pobranie"
    }
```

## Zasady modelu

### Pochodzenie ofert

- `Source` to identyfikator źródła: `remoteok` (Remote OK), `solidjobs` (SOLID.Jobs) albo `nofluffjobs` (No Fluff Jobs).
- `SourceOfferId` to identyfikator oferty w serwisie źródłowym (w No Fluff Jobs pole `reference`). Unikalny jest dopiero w parze z `Source`, bo różne serwisy mogą używać tych samych identyfikatorów.
- `SourceUrl` to link do oryginalnego ogłoszenia. Jest wymagany, bo warunki Remote OK i No Fluff Jobs wymagają linku do oryginału.
- Oferty Remote OK i SOLID.Jobs zostają w bazie bez limitu czasu, także po zniknięciu ze źródła (archiwum do statystyk); te źródła nie wymagają usuwania ofert. Oferty No Fluff Jobs ETL usuwa z `Offers`, gdy znikną ze źródła, bo zgoda NFJ pozwala pokazywać tylko bieżące oferty (warunki: `src/scraper/src/rynekit_scraper/sources/README.md`). Oferta znika, gdy nie było jej w dwóch ostatnich pełnych pobraniach NFJ zapisanych w `stg.ScrapeRuns` (jedno pobranie to za mało, bo listing przesuwa się w trakcie scrapowania i pojedyncze oferty potrafią z niego wypaść) albo gdy żaden przebieg scrapera, także niepełny, nie widział jej od 72 godzin (od ETL v6). Limit 72 godzin działa również wtedy, gdy w logu nie ma jeszcze dwóch pełnych pobrań albo gdy NFJ blokuje scraper, więc nieaktualne oferty nie zostają w bazie bez końca. 72 godziny to trzy dni przy codziennym uruchamianiu scrapera: oferta przetrwa dwa nieudane przebiegi z rzędu. **Uwaga:** jeśli scraper nie działa dłużej niż 3 dni, a ETL zostanie uruchomiony, usunie wszystkie oferty NFJ razem z ulubionymi użytkowników, które na nie wskazywały. Wrócą do bazy po kolejnym pobraniu, ale już bez ulubionych. To, czy scraper widział ofertę, ETL sprawdza po `stg.RawOffers.FetchedAt`, a nie po `Offers.FetchedAt`, bo świeży wiersz pominięty przy walidacji (np. bez firmy) nie odświeża oferty w `Offers`, choć oferta dalej jest na stronie. Razem z ofertą znika jej wiersz w `stg.RawOffers`, żeby surowy JSON z NFJ nie zostawał w stagingu. Usunięcie oferty usuwa kaskadowo jej `OfferSkills`, `OfferSalaries` i `FavoriteOffers`.

### Wynagrodzenie

- `SalaryMin` i `SalaryMax` przechowują wartości dokładnie tak, jak w ogłoszeniu. `NULL` oznacza brak widełek; nigdy nie zapisujemy `0`.
- `SalaryCurrency` to kod waluty ISO 4217, np. `PLN`, `USD`, `EUR`.
- `SalaryMinNormalized` i `SalaryMaxNormalized` są wypełniane przy przenoszeniu danych ze `stg.RawOffers` do `Offers`, po przeliczeniu na jedną walutę i jeden okres. Jednostka to PLN miesięcznie: USD i EUR przeliczane stałym kursem średnim NBP (w procedurze ETL; v4: tabela 233/A/NBP/2026 z 01.12.2026, USD 4,0779, EUR 4,4522), stawki roczne dzielone przez 12, godzinowe mnożone przez 168. Inne waluty nie są normalizowane. Kwoty poza zakresem 1000–200 000 zł/mies. traktujemy jako błąd źródła i zostawiamy `NULL`.
- W kolumnach `Offers` normalizujemy tylko stawki UoP, bo kwoty B2B i UoP nie są porównywalne (wszystkie rodzaje umów z osobna: `OfferSalaries`, niżej). Stawka innego rodzaju trafia tylko do `SalaryMin`/`SalaryMax` (widać ją na karcie oferty), a `...Normalized` zostaje `NULL`. Rodzaju umowy nie zapisujemy w `Offers`.
  - Remote OK: jedna stawka bez rodzaju umowy. Do v6 traktowana jak UoP, od v7 nie jest normalizowana w `Offers`, bo nie może wchodzić do mediany UoP (ustalenie zespołu). Jej kwota w PLN jest w `OfferSalaries` z `EmploymentType = NULL`.
  - SOLID.Jobs: stawka UoP, a gdy jej nie ma, stawka B2B.
  - No Fluff Jobs: jedna stawka na ofertę; `permanent` to UoP, a `b2b`, `zlecenie` i `intern` nie są normalizowane. Stawek dziennych (`Day`) nie zapisujemy wcale, bo `SalaryPeriod` nie ma takiej wartości.
- Check constraints `CK_Offers_SalaryRange` i `CK_Offers_SalaryNormalizedRange` pilnują, żeby minimum nie było większe od maksimum.

### Stawki według rodzaju umowy (`OfferSalaries`, od ETL v5)

- Jedna oferta może mieć kilka stawek, po jednej na rodzaj umowy. Wiersz `OfferSalaries` to jedna stawka.
- `EmploymentType` to enum zapisany jako tekst: `Permanent` (UoP), `B2B`, `Mandate` (umowa zlecenie), `Internship` (staż). `NULL` = rodzaj nieznany (Remote OK).
- Mapowanie źródeł:
  - SOLID.Jobs: `salary` i `secondarySalary`, do dwóch wierszy na ofertę (`UoP` → `Permanent`, `B2B` → `B2B`, `UZ` → `Mandate`, `Staż` → `Internship`). Gdy oba pola mają ten sam rodzaj umowy, bierzemy `salary`. Stawek `UoD` (umowa o dzieło) nie zapisujemy, bo enum nie ma takiego rodzaju.
  - No Fluff Jobs: jedna stawka z `salary.type` (`permanent` → `Permanent`, `b2b` → `B2B`, `zlecenie` → `Mandate`, `intern` → `Internship`). Stawek dziennych (`Day`) i innych typów nadal nie zapisujemy, więc `NULL` zawsze oznacza Remote OK.
  - Remote OK: jedna stawka z `EmploymentType = NULL`.
- Stawka bez kwot (od ETL v8, tylko No Fluff Jobs): gdy oferta ukrywa pensję (`salary.disclosedAt` inne niż `VISIBLE`), zapisujemy wiersz z samym `EmploymentType`, a kwoty, waluta i okres są `NULL`. Znamy więc rodzaj umowy, choć nie znamy kwoty. Do mediany i kwartyli takie wiersze nie wchodzą. Oferta z jawną stawką dzienną (`Day`) nadal nie ma wiersza.
- `...Normalized` (PLN miesięcznie, te same kursy, okresy i zakres 1000–200 000 zł co wyżej) liczymy **dla każdego rodzaju umowy**. Statystyki porównują stawki tylko w obrębie jednego rodzaju (np. mediana UoP osobno, mediana B2B osobno).
- Unikalny indeks (`OfferId`, `EmploymentType`) z filtrem `EmploymentType IS NOT NULL`: najwyżej jedna stawka danego rodzaju na ofertę.
- Check constraints `CK_OfferSalaries_SalaryRange` i `CK_OfferSalaries_SalaryNormalizedRange` jak w `Offers`.
- Przy każdym przetworzeniu oferty ETL usuwa jej stare stawki i wstawia nowe. Usunięcie oferty usuwa jej stawki (kaskada).
- Kolumny `Salary*` w `Offers` zostają na czas przejścia API i frontendu na `OfferSalaries` (ETL wypełnia je jak w v4, od v7 poza Remote OK, opisanym wyżej). Potem usuniemy je osobną migracją.

### Poziom stanowiska (`Offers.Seniority`, od ETL v8)

Enum zapisany jako tekst. `NULL` = źródło nie podaje poziomu (Remote OK) albo podało wartość spoza tabeli.

| `Seniority` | No Fluff Jobs (`seniority`, pierwsza wartość) | SOLID.Jobs (`experienceLevel`) |
|---|---|---|
| `Intern` | `Trainee` | `Intern` |
| `Junior` | `Junior` | `Junior` |
| `Mid` | `Mid` | `Regular` |
| `Senior` | `Senior` | `Senior` |
| `Lead` | `Expert`, `Lead`, `Head` | brak |

Migracja `AddOfferSeniorityEtlV8` zeruje `ProcessedAt` ofert No Fluff Jobs i SOLID.Jobs, więc poziomy pojawią się dopiero po uruchomieniu ETL (`EXEC stg.usp_ProcessRawOffers`).

### Statystyki UoP i B2B (`dbo.vw_SalaryStatsByContract`)

Widok z gotowymi statystykami wynagrodzeń do strony `/statystyki`, liczony z `OfferSalaries`. Tworzy go migracja `SalaryStatsByContract`.

- Zawsze dwa wiersze: `EmploymentType = Permanent` (UoP) i `B2B`. Gdy nie ma stawek danego rodzaju, `OfferCount = 0`, a kwoty są `NULL`.
- Kolumny: `OfferCount` (ile stawek weszło do statystyk), `LowerQuartileSalary` (25. percentyl), `MedianSalary`, `UpperQuartileSalary` (75. percentyl), `SalaryCurrency` (zawsze `PLN`). Kwoty w PLN miesięcznie, zaokrąglone do pełnych złotych.
- Na każdą stawkę bierzemy środek widełek `(min + max) / 2` z kolumn `...Normalized`, a gdy jest tylko jedna granica, tę granicę (tak samo liczy obecna mediana w API). Percentyle liczy `PERCENTILE_CONT`, więc przy parzystej liczbie stawek mediana to średnia dwóch środkowych.
- Nie wchodzą: Remote OK (`EmploymentType = NULL`), umowy zlecenie, staże i kwoty spoza 1000–200 000 zł/mies. (ETL zostawia je jako `NULL`). Oferta, która ma stawkę UoP i B2B, liczy się w obu wierszach.
- Przykład odczytu: `SELECT EmploymentType, OfferCount, MedianSalary FROM dbo.vw_SalaryStatsByContract;`

### Pozostałe

- `WorkMode` i `SalaryPeriod` są zapisywane jako tekst, żeby zapytania SQL były czytelne.
- No Fluff Jobs: `WorkMode` pochodzi z `location.type` (`remote`, `hybrid`, `onsite`), bo `fullyRemote` w liście ofert jest zawsze `false`. `Location` to miasta z `location.places` bez wpisu `Remote`, z angielskimi nazwami głównych miast zamienionymi na polskie (np. `Warsaw` → `Warszawa`).
- Usunięcie firmy nie usuwa jej ofert (`DeleteBehavior.Restrict`).
- `Skills` to wspólny słownik dla ofert i CV, więc dopasowanie CV do oferty to złączenie po `SkillId`.
- Konta użytkowników obsługuje ASP.NET Core Identity (`AppUser : IdentityUser`). Aplikacja nie przechowuje haseł samodzielnie, tylko ich skróty.
- Kolumny z datą utworzenia (`Offers.FetchedAt`, `RawOffers.FetchedAt`, `Cvs.UploadedAt`, `FavoriteOffers.CreatedAt`) mają domyślną wartość `SYSUTCDATETIME()`.

### Słownik technologii i aliasy

- `Skills.Category` to enum zapisany jako tekst (`nvarchar(20)`), z wartościami `Other`, `Technology`, `Role`, `Level`. Domyślna wartość to `Other`.
- Migracja `AddSkillCategoryAndAliases` zakłada słownik znanych skilli z kategoriami. Tagi spoza słownika dostają kategorię `Other`.
- Migracja `ExtendTechnologyDictionary` dopisuje kolejne technologie (np. `java`, `c#`, `aws`) i aliasy (np. `c sharp` → `c#`, `dot net` → `.net`).
- Migracja `CleanupSkillDictionary` zmienia nazwy `cloud` → `cloud technologies` i `golang` → `go` (stare nazwy zostają aliasami) oraz przestawia `api` i `microsoft` na `Other`.
- Migracja `ExtendTechnologyDictionaryNfjSolid` dopisuje technologie z No Fluff Jobs i SOLID.Jobs (np. `spring boot`, `kafka`, `databricks`) i aliasy (np. `rest` → `rest api`, `oracle db` → `oracle`). W `Other` zostają praktyki i metodyki (`ci/cd`, `agile`), notacje (`uml`, `bpmn`), narzędzia do organizacji pracy (`jira`, `confluence`) i kompetencje miękkie.
- Statystyki (a docelowo też analiza CV) liczą tylko skille z kategorią `Technology`, bo w `Other` trafiają głównie branże i inne tagi (np. `digital nomad`, `medical`). Technologię, której brakuje w statystykach, dopisujemy do słownika nową migracją z kategorią `Technology` (wzór: `ExtendTechnologyDictionary`).
- `SkillAliases` mapuje wariant zapisu (np. `node.js`, `nodejs`, `k8s`) na skill docelowy (`node`, `kubernetes`). `Alias` jest unikalny, a usunięcie skilla usuwa jego aliasy.
- Nazwy skilli i aliasów zapisujemy małymi literami, bez spacji na początku i końcu, maksymalnie 100 znaków (tak samo normalizuje je ETL).

Przepływ tagu z Remote OK do słownika:

1. Scraper zapisuje ofertę z tagami do `stg.RawOffers`.
2. `stg.usp_ProcessRawOffers` normalizuje każdy tag (`LOWER`, `TRIM`, obcięcie do 100 znaków).
3. W każdym przebiegu ETL `dbo.usp_MergeSkillAliases` scala duplikaty: skill, którego nazwa jest aliasem innego skilla, oddaje swoje powiązania z ofertami i CV skillowi docelowemu i jest usuwany. Dzięki temu alias dodany później (np. `vue.js` → `vue` przy istniejącym skillu `vue.js`) zostanie scalony przy następnym uruchomieniu ETL. Łańcuch aliasów (alias wskazuje na skill, który sam jest duplikatem) jest rozwiązywany do skilla końcowego. Cykl aliasów (np. `a` → `b` i `b` → `a`) kończy procedurę błędem 50001 i wymaga ręcznej poprawki `SkillAliases`.
4. Dopiero po scaleniu tag będący aliasem jest zamieniany na nazwę skilla docelowego (w tej samej transakcji). Kolejność jest ważna: przy odwrotnej łańcuch aliasów odtwarzałby usunięty duplikat.
5. Tag, którego nie ma w `Skills`, trafia do słownika jako nowy skill z kategorią `Other`.

Scalenie duplikatów jest nieodwracalne: cofnięcie migracji nie przywróci usuniętych skilli ani ich pierwotnych powiązań.

## Kontrakt scrapera ze `stg.RawOffers`

Scraper zapisuje surowe dane tylko do `stg.RawOffers`. Para `(Source, SourceOfferId)` jest unikalna, więc ta sama oferta pobrana ponownie musi zaktualizować istniejący wiersz, a nie wstawić nowy. Zwykły `INSERT` zakończy się błędem duplikatu.

Przy ponownym pobraniu scraper nadpisuje `RawJson` i `FetchedAt` oraz ustawia `ProcessedAt = NULL`, żeby ETL przetworzył ofertę jeszcze raz:

```sql
MERGE stg.RawOffers AS t
USING (VALUES (@Source, @SourceOfferId, @SourceUrl, @RawJson))
    AS s (Source, SourceOfferId, SourceUrl, RawJson)
ON t.Source = s.Source AND t.SourceOfferId = s.SourceOfferId
WHEN MATCHED THEN
    UPDATE SET SourceUrl = s.SourceUrl, RawJson = s.RawJson,
               FetchedAt = SYSUTCDATETIME(), ProcessedAt = NULL
WHEN NOT MATCHED THEN
    INSERT (Source, SourceOfferId, SourceUrl, RawJson)
    VALUES (s.Source, s.SourceOfferId, s.SourceUrl, s.RawJson);
```

Kolumna `ProcessedAt` z wartością `NULL` oznacza ofertę, której ETL jeszcze nie obsłużył. Od v4 ETL ustawia `ProcessedAt` także dla wierszy, które pominął (brak firmy lub tytułu, niepoprawny JSON), żeby nie wczytywać ich przy każdym uruchomieniu. Od v6 ETL nie ustawia `ProcessedAt` dla wierszy, które scraper odświeżył już po starcie procedury (`FetchedAt` późniejszy niż start ETL), bo procedura przetworzyła ich starą treść. Takie wiersze przetworzy następne uruchomienie. Wiersze źródła, którego procedura jeszcze nie obsługuje, zostają z `NULL` i czekają na nową wersję ETL. Długości kolumn (`Source` 50, `SourceOfferId` 100, `SourceUrl` 500) trzeba zweryfikować na danych z pierwszego zaimplementowanego źródła.

### `stg.ScrapeRuns`

Log przebiegów scrapera, po jednym wierszu na źródło w każdym uruchomieniu. Scraper wstawia wiersz przed pobieraniem (`StartedAt`), a na końcu ustawia `FinishedAt`, `OfferCount` i `Completed`. `Completed = 1` oznacza, że źródło zostało przejrzane do końca. Dla No Fluff Jobs to przejście przez wszystkie strony (`totalPages`). Błąd HTTP albo zadziałanie bezpiecznika stronicowania zostawia `Completed = 0`, więc ETL nie usunie na podstawie takiego przebiegu żadnych ofert. Pusta lista ofert z NFJ też daje `Completed = 0`. Scraper pisze do logu osobnym połączeniem z autocommitem, więc wpis nie trzyma blokady przez cały crawl i nie blokuje ETL. Oferty źródła są zatwierdzane (co 100 ofert i na końcu źródła), zanim przebieg dostanie `Completed = 1`. Błąd zapisu do logu (np. brak tabeli) scraper tylko loguje, oferty i tak trafiają do `stg.RawOffers`. Tabela nie jest w modelu EF: tworzy ją migracja `AddNoFluffJobsToEtl` skryptem SQL, pisze do niej tylko scraper, a czyta tylko ETL.