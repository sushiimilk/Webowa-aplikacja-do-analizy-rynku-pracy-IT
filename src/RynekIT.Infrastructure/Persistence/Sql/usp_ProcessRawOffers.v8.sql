CREATE OR ALTER PROCEDURE stg.usp_ProcessRawOffers
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- v5: stawki dla kazdego typu umowy (UoP, B2B, zlecenie, staz) w dbo.OfferSalaries,
    --     przeliczone na PLN/mies. dla wszystkich typow. Kolumny Salary* w dbo.Offers bez zmian (jak w v4).
    -- v6: oferty NFJ wygasaja takze po @NfjMaxAgeHours bez zadnego przebiegu scrapera, ktory je widzial;
    --     wiersze stagingu odswiezone przez scraper w trakcie ETL zostaja nieprzetworzone.
    -- v7: Salary*Normalized w dbo.Offers tylko dla UoP, bez Remote OK (patrz #4).
    -- v8: Seniority w dbo.Offers (NFJ seniority, SOLID experienceLevel), NFJ z ukryta pensja dostaje wiersz w OfferSalaries bez kwot (patrz #4d).

    -- kursy srednie NBP do przeliczenia na PLN, tabela 233/A/NBP/2026 z 2026-12-01
    -- (zmiana kursu = nowa wersja procedury)
    DECLARE @UsdToPln decimal(9,4) = 4.0779;
    DECLARE @EurToPln decimal(9,4) = 4.4522;

    -- oferty No Fluff Jobs, ktorych nie bylo w tylu ostatnich PELNYCH pobraniach, sa usuwane
    -- (warunek 4 zgody NFJ). Pelne pobranie scraper zapisuje w stg.ScrapeRuns (Completed = 1)
    -- dopiero po ostatniej stronie. 2 zamiast 1, bo listing przesuwa sie w trakcie scrapowania
    -- i pojedyncze oferty potrafia wypasc z jednego przebiegu.
    DECLARE @NfjKeepRuns int = 2;

    -- niezaleznie od pelnych pobran: oferta NFJ, ktorej zaden przebieg scrapera (takze niepelny)
    -- nie widzial przez tyle godzin, jest usuwana. Chroni przed trzymaniem nieaktualnych ofert,
    -- gdy NFJ blokuje scraper albo w logu nie ma jeszcze @NfjKeepRuns pelnych pobran.
    -- 72 h = trzy dni przy codziennym uruchamianiu scrapera: oferta przetrwa dwa nieudane
    -- przebiegi z rzedu, a nieaktualna nie zostaje w bazie dluzej niz 3 dni.
    DECLARE @NfjMaxAgeHours int = 72;

    -- start ETL: wiersze stagingu odswiezone pozniej przetworzy nastepne uruchomienie (#12)
    DECLARE @etlStart datetime2 = SYSUTCDATETIME();

    -- granica: pozniejsza z dwoch - start @NfjKeepRuns-tego od konca pelnego pobrania NFJ
    -- albo @NfjMaxAgeHours przed startem ETL. Starszy FetchedAt = oferta do usuniecia.
    DECLARE @nfjCutoff datetime2 = DATEADD(HOUR, -@NfjMaxAgeHours, @etlStart);
    DECLARE @nfjRunsCutoff datetime2 = NULL;

    IF (SELECT COUNT(*) FROM stg.ScrapeRuns WHERE Source = N'nofluffjobs' AND Completed = 1) >= @NfjKeepRuns
        SELECT @nfjRunsCutoff = MIN(r.StartedAt)
        FROM (
            SELECT TOP (@NfjKeepRuns) StartedAt
            FROM stg.ScrapeRuns
            WHERE Source = N'nofluffjobs' AND Completed = 1
            ORDER BY StartedAt DESC
        ) r;

    IF @nfjRunsCutoff > @nfjCutoff
        SET @nfjCutoff = @nfjRunsCutoff;

    -- #1. tabela tymczasowa
    CREATE TABLE #batch (
        RawId               bigint        NOT NULL PRIMARY KEY,
        Source              nvarchar(50)  NOT NULL,
        SourceOfferId       nvarchar(100) NOT NULL,
        SourceUrl           nvarchar(500) NOT NULL,
        Company             nvarchar(200) NULL,
        Title               nvarchar(300) NULL,
        Location            nvarchar(200) NULL,
        WorkMode            nvarchar(20)  NOT NULL,
        Seniority           nvarchar(20)  NULL,
        SalaryMin           decimal(12,2) NULL,
        SalaryMax           decimal(12,2) NULL,
        SalaryCurrency      nchar(3)      NULL,
        SalaryPeriod        nvarchar(10)  NULL,
        EmploymentType      nvarchar(20)  NULL,
        SalaryMinNormalized decimal(12,2) NULL,
        SalaryMaxNormalized decimal(12,2) NULL,
        PublishedAt         datetime2     NULL,
        Description         nvarchar(max) NULL,
        FetchedAt           datetime2     NOT NULL,
        Tags                nvarchar(max) NULL
    );

    -- #1b. stawki: jeden wiersz na typ umowy (zapis do dbo.OfferSalaries)
    CREATE TABLE #salaries (
        RawId               bigint        NOT NULL,
        EmploymentType      nvarchar(20)  NULL,
        SalaryMin           decimal(12,2) NULL,
        SalaryMax           decimal(12,2) NULL,
        SalaryCurrency      nchar(3)      NULL,
        SalaryPeriod        nvarchar(10)  NULL,
        SalaryMinNormalized decimal(12,2) NULL,
        SalaryMaxNormalized decimal(12,2) NULL
    );

    -- #2a. Remote OK (zawsze zdalnie, wynagrodzenie w USD za rok)
    INSERT INTO #batch (RawId, Source, SourceOfferId, SourceUrl, Company, Title, Location, WorkMode,
                        SalaryMin, SalaryMax, SalaryCurrency, SalaryPeriod, PublishedAt, Description, FetchedAt, Tags)
    SELECT
        r.Id, r.Source, r.SourceOfferId, r.SourceUrl,
        LEFT(NULLIF(TRIM(j.Company),  ''), 200),
        LEFT(NULLIF(TRIM(j.Position), ''), 300),
        LEFT(NULLIF(TRIM(j.Location), ''), 200),
        N'Remote',
        NULLIF(j.SalaryMin, 0),
        NULLIF(j.SalaryMax, 0),
        CASE WHEN NULLIF(j.SalaryMin, 0) IS NOT NULL OR NULLIF(j.SalaryMax, 0) IS NOT NULL THEN N'USD' END,
        CASE WHEN NULLIF(j.SalaryMin, 0) IS NOT NULL OR NULLIF(j.SalaryMax, 0) IS NOT NULL THEN N'Year' END,
        CONVERT(datetime2, SWITCHOFFSET(TRY_CONVERT(datetimeoffset, j.PublishedAt), '+00:00')),
        j.Description,
        r.FetchedAt,
        j.Tags
    FROM stg.RawOffers r
    CROSS APPLY OPENJSON(r.RawJson)
    WITH (
        Company     nvarchar(400)  '$.company',
        Position    nvarchar(600)  '$.position',
        Location    nvarchar(400)  '$.location',
        SalaryMin   decimal(12,2)  '$.salary_min',
        SalaryMax   decimal(12,2)  '$.salary_max',
        PublishedAt nvarchar(50)   '$.date',
        Description nvarchar(max)  '$.description',
        Tags        nvarchar(max)  '$.tags' AS JSON
    ) j
    WHERE r.ProcessedAt IS NULL
      AND r.Source = N'remoteok'
      AND ISJSON(r.RawJson, OBJECT) = 1;

    -- #2b. SOLID.Jobs (stawka UoP, a gdy jej nie ma B2B; z salary albo secondarySalary)
    INSERT INTO #batch (RawId, Source, SourceOfferId, SourceUrl, Company, Title, Location, WorkMode,
                        Seniority, SalaryMin, SalaryMax, SalaryCurrency, SalaryPeriod,
                        EmploymentType, PublishedAt, Description, FetchedAt, Tags)
    SELECT
        r.Id, r.Source, r.SourceOfferId, r.SourceUrl,
        LEFT(NULLIF(TRIM(j.Company), ''), 200),
        LEFT(NULLIF(TRIM(j.Title),   ''), 300),
        LEFT(loc.Location, 200),
        CASE WHEN j.IsRemote = 1 THEN N'Remote'
             WHEN j.IsHybrid = 1 THEN N'Hybrid'
             ELSE N'Onsite' END,
        CASE j.ExperienceLevel WHEN N'Intern'  THEN N'Intern'
                               WHEN N'Junior'  THEN N'Junior'
                               WHEN N'Regular' THEN N'Mid'
                               WHEN N'Senior'  THEN N'Senior' END,
        uop.SalaryFrom,
        uop.SalaryTo,
        uop.Currency,
        uop.Period,
        uop.EmploymentType,
        CONVERT(datetime2, SWITCHOFFSET(TRY_CONVERT(datetimeoffset, j.ValidFrom), '+00:00')),
        j.Description,
        r.FetchedAt,
        j.Skills
    FROM stg.RawOffers r
    CROSS APPLY OPENJSON(r.RawJson)
    WITH (
        Company     nvarchar(400) '$.company',
        Title       nvarchar(600) '$.title',
        Locations   nvarchar(max) '$.locations' AS JSON,
        IsRemote    bit           '$.isRemote',
        IsHybrid    bit           '$.isHybrid',
        ExperienceLevel nvarchar(20)  '$.experienceLevel',
        Salary      nvarchar(max) '$.salary' AS JSON,
        Salary2     nvarchar(max) '$.secondarySalary' AS JSON,
        ValidFrom   nvarchar(50)  '$.validFrom',
        Description nvarchar(max) '$.description',
        Skills      nvarchar(max) '$.skills' AS JSON
    ) j
    OUTER APPLY (
        SELECT STRING_AGG(NULLIF(TRIM(l.value), ''), N', ') WITHIN GROUP (ORDER BY CAST(l.[key] AS int)) AS Location
        FROM OPENJSON(j.Locations) l
    ) loc
    OUTER APPLY (
        SELECT TOP 1
            NULLIF(s.SalaryFrom, 0) AS SalaryFrom,
            NULLIF(s.SalaryTo, 0)   AS SalaryTo,
            UPPER(s.Currency) AS Currency,
            CASE s.Period WHEN N'Hour' THEN N'Hour' WHEN N'Month' THEN N'Month' WHEN N'Year' THEN N'Year' END AS Period,
            CASE s.EmploymentType WHEN N'UoP' THEN N'UoP' WHEN N'B2B' THEN N'B2B' END AS EmploymentType
        FROM (VALUES (1, j.Salary), (2, j.Salary2)) v (Prio, Json)
        CROSS APPLY OPENJSON(v.Json)
        WITH (
            EmploymentType nvarchar(20)  '$.employmentType',
            SalaryFrom     decimal(12,2) '$.from',
            SalaryTo       decimal(12,2) '$.to',
            Currency       nchar(3)      '$.currency',
            Period         nvarchar(10)  '$.period'
        ) s
        WHERE s.EmploymentType IN (N'UoP', N'B2B')
          AND s.Period IN (N'Hour', N'Month', N'Year')
        ORDER BY CASE WHEN s.EmploymentType = N'UoP' THEN 0 ELSE 1 END, v.Prio
    ) uop
    WHERE r.ProcessedAt IS NULL
      AND r.Source = N'solidjobs'
      AND ISJSON(r.RawJson, OBJECT) = 1;

    -- #2c. No Fluff Jobs (jedna stawka na oferte: permanent = UoP, b2b, zlecenie, intern;
    --      lista nie ma opisu oferty; technologie w tiles z type = requirement;
    --      tryb pracy w location.type - fullyRemote w liscie ofert jest zawsze false)
    INSERT INTO #batch (RawId, Source, SourceOfferId, SourceUrl, Company, Title, Location, WorkMode,
                        Seniority, SalaryMin, SalaryMax, SalaryCurrency, SalaryPeriod,
                        EmploymentType, PublishedAt, Description, FetchedAt, Tags)
    SELECT
        r.Id, r.Source, r.SourceOfferId, r.SourceUrl,
        LEFT(NULLIF(TRIM(j.Company), ''), 200),
        LEFT(NULLIF(TRIM(j.Title),   ''), 300),
        LEFT(loc.Location, 200),
        CASE LOWER(j.LocationType) WHEN N'remote' THEN N'Remote'
                                   WHEN N'hybrid' THEN N'Hybrid'
                                   WHEN N'onsite' THEN N'Onsite'
                                   ELSE CASE WHEN j.FullyRemote = 1 THEN N'Remote' ELSE N'Onsite' END END,
        CASE j.Seniority WHEN N'Trainee' THEN N'Intern'
                        WHEN N'Junior' THEN N'Junior'
                        WHEN N'Mid' THEN N'Mid'
                        WHEN N'Senior' THEN N'Senior'
                        WHEN N'Expert' THEN N'Lead'
                        WHEN N'Lead' THEN N'Lead'
                        WHEN N'Head' THEN N'Lead' END,
        sal.SalaryFrom,
        sal.SalaryTo,
        CASE WHEN sal.HasSalary = 1 THEN UPPER(j.SalaryCurrency) END,
        CASE WHEN sal.HasSalary = 1 THEN
            CASE j.SalaryPeriod WHEN N'Hour' THEN N'Hour' WHEN N'Month' THEN N'Month' WHEN N'Year' THEN N'Year' END
        END,
        CASE LOWER(j.SalaryType) WHEN N'permanent' THEN N'UoP'
                                 WHEN N'b2b'       THEN N'B2B'
                                 ELSE N'Inna' END,
        CASE WHEN j.Posted > 0
             THEN DATEADD(MILLISECOND, CAST(j.Posted % 1000 AS int),
                          DATEADD(SECOND, CAST(j.Posted / 1000 AS int), CAST('19700101' AS datetime2))) END,
        NULL,
        r.FetchedAt,
        tg.Tags
    FROM stg.RawOffers r
    CROSS APPLY OPENJSON(r.RawJson)
    WITH (
        Company        nvarchar(400) '$.name',
        Title          nvarchar(600) '$.title',
        FullyRemote    bit           '$.fullyRemote',
        LocationType   nvarchar(20)  '$.location.type',
        Seniority      nvarchar(20)  '$.seniority[0]',
        Posted         bigint        '$.posted',
        Places         nvarchar(max) '$.location.places' AS JSON,
        SalaryFrom     decimal(12,2) '$.salary.from',
        SalaryTo       decimal(12,2) '$.salary.to',
        SalaryType     nvarchar(20)  '$.salary.type',
        SalaryCurrency nchar(3)      '$.salary.currency',
        SalaryPeriod   nvarchar(10)  '$.salary.period',
        Tiles          nvarchar(max) '$.tiles.values' AS JSON
    ) j
    -- stawki dzienne (Day) pomijamy: enum SalaryPeriod ich nie zna, a bez okresu kwota bylaby mylaca
    CROSS APPLY (
        SELECT
            CASE WHEN j.SalaryPeriod IN (N'Hour', N'Month', N'Year') THEN NULLIF(j.SalaryFrom, 0) END AS SalaryFrom,
            CASE WHEN j.SalaryPeriod IN (N'Hour', N'Month', N'Year') THEN NULLIF(j.SalaryTo, 0)   END AS SalaryTo,
            CASE WHEN j.SalaryPeriod IN (N'Hour', N'Month', N'Year')
                  AND (NULLIF(j.SalaryFrom, 0) IS NOT NULL OR NULLIF(j.SalaryTo, 0) IS NOT NULL)
                 THEN 1 ELSE 0 END AS HasSalary
    ) sal
    -- miasta bez powtorzen, w kolejnosci z oferty; bez "Remote" (tryb pracy jest w WorkMode),
    -- angielskie nazwy miast zamienione na polskie (NCHAR, zeby plik zostal w ASCII)
    OUTER APPLY (
        SELECT STRING_AGG(c.City, N', ') WITHIN GROUP (ORDER BY c.FirstKey) AS Location
        FROM (
            SELECT CAST(pc.City AS nvarchar(max)) AS City,
                   MIN(CAST(p.[key] AS int)) AS FirstKey
            FROM OPENJSON(j.Places) p
            CROSS APPLY (SELECT TRIM(JSON_VALUE(p.value, '$.city')) AS RawCity) pr
            CROSS APPLY (
                SELECT CASE pr.RawCity
                           WHEN N'Warsaw'  THEN N'Warszawa'
                           WHEN N'Cracow'  THEN N'Krak' + NCHAR(243) + N'w'
                           WHEN N'Krakow'  THEN N'Krak' + NCHAR(243) + N'w'
                           WHEN N'Wroclaw' THEN N'Wroc' + NCHAR(322) + N'aw'
                           WHEN N'Gdansk'  THEN N'Gda' + NCHAR(324) + N'sk'
                           WHEN N'Poznan'  THEN N'Pozna' + NCHAR(324)
                           WHEN N'Lodz'    THEN NCHAR(321) + NCHAR(243) + N'd' + NCHAR(378)
                           ELSE pr.RawCity
                       END AS City
            ) pc
            WHERE NULLIF(pr.RawCity, '') IS NOT NULL
              AND pr.RawCity <> N'Remote'
            GROUP BY pc.City
        ) c
    ) loc
    -- technologie jako tablica tekstow JSON (jak w Remote OK), zeby krok #6 je rozbil
    OUTER APPLY (
        SELECT N'[' + STRING_AGG(CAST(N'"' + STRING_ESCAPE(TRIM(v.Value), 'json') + N'"' AS nvarchar(max)), N',') + N']' AS Tags
        FROM OPENJSON(j.Tiles)
        WITH (
            Value nvarchar(200) '$.value',
            Type  nvarchar(50)  '$.type'
        ) v
        WHERE v.Type = N'requirement'
          AND NULLIF(TRIM(v.Value), '') IS NOT NULL
    ) tg
    WHERE r.ProcessedAt IS NULL
      AND r.Source = N'nofluffjobs'
      AND ISJSON(r.RawJson, OBJECT) = 1;

    -- #2d. NFJ sprzed granicy (@nfjCutoff) nie wchodza do Offers: w #12b i tak zostana usuniete
    --      razem z wierszem stagingu, a tu dodalyby firmy i skille bez ofert
    DELETE FROM #batch
    WHERE Source = N'nofluffjobs'
      AND FetchedAt < @nfjCutoff;

    -- #3. odwrocone widelki
    UPDATE #batch
    SET SalaryMin = SalaryMax, SalaryMax = SalaryMin
    WHERE SalaryMin > SalaryMax;

    -- #4. wynagrodzenie w PLN miesiecznie w dbo.Offers - tylko UoP.
    --     Remote OK nie podaje typu umowy, wiec nie moze wchodzic do mediany UoP (ustalenie zespolu).
    --     Stawki wszystkich typow umow, z Remote OK wlacznie, sa w dbo.OfferSalaries (#4c-#4e).
    UPDATE b
    SET SalaryMinNormalized = ROUND(b.SalaryMin * c.Rate * p.Mul / p.Div, 2),
        SalaryMaxNormalized = ROUND(b.SalaryMax * c.Rate * p.Mul / p.Div, 2)
    FROM #batch b
    JOIN (VALUES (N'PLN', CAST(1 AS decimal(9,4))), (N'USD', @UsdToPln), (N'EUR', @EurToPln)) c (Currency, Rate)
        ON c.Currency = b.SalaryCurrency
    JOIN (VALUES (N'Month', 1, 1), (N'Year', 1, 12), (N'Hour', 168, 1)) p (Period, Mul, Div)
        ON p.Period = b.SalaryPeriod
    WHERE b.EmploymentType = N'UoP';

    -- #4b. kwoty spoza sensownego zakresu (bledy w zrodle) nie ida do statystyk
    UPDATE #batch
    SET SalaryMinNormalized = NULL, SalaryMaxNormalized = NULL
    WHERE SalaryMinNormalized < 1000 OR SalaryMaxNormalized < 1000
       OR SalaryMinNormalized > 200000 OR SalaryMaxNormalized > 200000;

    -- #4c. stawki SOLID: salary i secondarySalary (do dwoch wierszy na oferte;
    --      gdy oba maja ten sam typ umowy, bierzemy salary).
    --      "Staz" (NCHAR, zeby plik zostal w ASCII) = Internship; UoD (umowa o dzielo) pomijamy,
    --      bo enum EmploymentType jej nie zna.
    INSERT INTO #salaries (RawId, EmploymentType, SalaryMin, SalaryMax, SalaryCurrency, SalaryPeriod)
    SELECT RawId, EmploymentType, SalaryFrom, SalaryTo, Currency, Period
    FROM (
        SELECT
            b.RawId,
            CASE s.EmploymentType WHEN N'UoP' THEN N'Permanent'
                                  WHEN N'B2B' THEN N'B2B'
                                  WHEN N'UZ'  THEN N'Mandate'
                                  WHEN N'Sta' + NCHAR(380) THEN N'Internship' END AS EmploymentType,
            NULLIF(s.SalaryFrom, 0) AS SalaryFrom,
            NULLIF(s.SalaryTo, 0)   AS SalaryTo,
            UPPER(s.Currency)       AS Currency,
            s.Period,
            ROW_NUMBER() OVER (PARTITION BY b.RawId, s.EmploymentType ORDER BY v.Prio) AS Nr
        FROM #batch b
        JOIN stg.RawOffers r ON r.Id = b.RawId
        CROSS APPLY OPENJSON(r.RawJson)
        WITH (
            Salary  nvarchar(max) '$.salary' AS JSON,
            Salary2 nvarchar(max) '$.secondarySalary' AS JSON
        ) j
        CROSS APPLY (VALUES (1, j.Salary), (2, j.Salary2)) v (Prio, Json)
        CROSS APPLY OPENJSON(v.Json)
        WITH (
            EmploymentType nvarchar(20)  '$.employmentType',
            SalaryFrom     decimal(12,2) '$.from',
            SalaryTo       decimal(12,2) '$.to',
            Currency       nchar(3)      '$.currency',
            Period         nvarchar(10)  '$.period'
        ) s
        WHERE b.Source = N'solidjobs'
          AND s.EmploymentType IN (N'UoP', N'B2B', N'UZ', N'Sta' + NCHAR(380))
          AND s.Period IN (N'Hour', N'Month', N'Year')
          AND (NULLIF(s.SalaryFrom, 0) IS NOT NULL OR NULLIF(s.SalaryTo, 0) IS NOT NULL)
    ) x
    WHERE x.Nr = 1;

    -- #4d. stawki NFJ (jedna na oferte, typ z salary.type) i Remote OK (typ nieznany = NULL);
    --      kwoty, waluta i okres jak w #batch (NFJ: stawki dzienne pominiete juz w #2c).
    --      Nieznany typ NFJ pomijamy, zeby NULL zawsze znaczyl Remote OK.
    INSERT INTO #salaries (RawId, EmploymentType, SalaryMin, SalaryMax, SalaryCurrency, SalaryPeriod)
    SELECT
        b.RawId,
        CASE WHEN b.Source = N'nofluffjobs' THEN
            CASE LOWER(j.SalaryType) WHEN N'permanent' THEN N'Permanent'
                                     WHEN N'b2b'       THEN N'B2B'
                                     WHEN N'zlecenie'  THEN N'Mandate'
                                     WHEN N'intern'    THEN N'Internship' END
        END,
        b.SalaryMin, b.SalaryMax, b.SalaryCurrency, b.SalaryPeriod
    FROM #batch b
    JOIN stg.RawOffers r ON r.Id = b.RawId
    CROSS APPLY OPENJSON(r.RawJson)
    WITH (
        SalaryType nvarchar(20) '$.salary.type',
        DisclosedAt nvarchar(30) '$.salary.disclosedAt'
    ) j
    WHERE (b.Source = N'remoteok'
            AND (b.SalaryMin IS NOT NULL OR b.SalaryMax IS NOT NULL))
        OR (b.Source = N'nofluffjobs'
            AND LOWER(j.SalaryType) IN (N'permanent', N'b2b', N'zlecenie', N'intern')
            AND (b.SalaryMin IS NOT NULL OR b.SalaryMax IS NOT NULL OR j.DisclosedAt <> N'VISIBLE'));

    -- #4e. odwrocone widelki, przeliczenie na PLN/mies. dla KAZDEGO typu umowy, kwoty spoza zakresu
    UPDATE #salaries
    SET SalaryMin = SalaryMax, SalaryMax = SalaryMin
    WHERE SalaryMin > SalaryMax;

    UPDATE s
    SET SalaryMinNormalized = ROUND(s.SalaryMin * c.Rate * p.Mul / p.Div, 2),
        SalaryMaxNormalized = ROUND(s.SalaryMax * c.Rate * p.Mul / p.Div, 2)
    FROM #salaries s
    JOIN (VALUES (N'PLN', CAST(1 AS decimal(9,4))), (N'USD', @UsdToPln), (N'EUR', @EurToPln)) c (Currency, Rate)
        ON c.Currency = s.SalaryCurrency
    JOIN (VALUES (N'Month', 1, 1), (N'Year', 1, 12), (N'Hour', 168, 1)) p (Period, Mul, Div)
        ON p.Period = s.SalaryPeriod;

    UPDATE #salaries
    SET SalaryMinNormalized = NULL, SalaryMaxNormalized = NULL
    WHERE SalaryMinNormalized < 1000 OR SalaryMaxNormalized < 1000
       OR SalaryMinNormalized > 200000 OR SalaryMaxNormalized > 200000;

    -- #5. usuwanie ofert bez firmy lub bez tytulu (zapamietane, zeby oznaczyc je w stagingu w #12)
    DECLARE @skippedIds TABLE (RawId bigint PRIMARY KEY);

    DELETE FROM #batch
    OUTPUT deleted.RawId INTO @skippedIds
    WHERE Company IS NULL OR Title IS NULL;

    -- #5b. wiersze obslugiwanych zrodel z niepoprawnym JSON-em tez sa pomijane
    -- (wiersze nieznanych zrodel zostaja nieprzetworzone - czekaja na nowa wersje ETL)
    INSERT INTO @skippedIds (RawId)
    SELECT r.Id
    FROM stg.RawOffers r
    WHERE r.ProcessedAt IS NULL
      AND r.Source IN (N'remoteok', N'solidjobs', N'nofluffjobs')
      AND ISJSON(r.RawJson, OBJECT) = 0;

    DECLARE @skipped int = (SELECT COUNT(*) FROM @skippedIds);
    DECLARE @expired int = 0;

    -- #6. tagi na osobne wiersze (Remote OK i NFJ: tablica tekstow, SOLID: tablica obiektow z polem name)
    CREATE TABLE #tags (
        RawId     bigint        NOT NULL,
        SkillName nvarchar(100) NOT NULL
    );

    INSERT INTO #tags (RawId, SkillName)
    SELECT DISTINCT b.RawId, LEFT(LOWER(TRIM(x.Name)), 100)
    FROM #batch b
    CROSS APPLY OPENJSON(b.Tags) t
    CROSS APPLY (SELECT CASE WHEN t.type = 5 THEN JSON_VALUE(t.value, '$.name') ELSE t.value END AS Name) x
    WHERE NULLIF(TRIM(x.Name), '') IS NOT NULL;

    -- #7. mapowanie wiersz stagingu -> Id oferty
    DECLARE @map TABLE (RawId bigint, OfferId int, Akcja nvarchar(10));

    BEGIN TRY
        BEGIN TRANSACTION;

        -- #7a. scalenie skilli, ktore w miedzyczasie dostaly alias
        EXEC dbo.usp_MergeSkillAliases;

        -- #7b. zamiana aliasow na skill docelowy (po scaleniu)
        UPDATE tg
        SET SkillName = s.Name
        FROM #tags tg
        JOIN dbo.SkillAliases a ON a.Alias = tg.SkillName
        JOIN dbo.Skills s       ON s.Id = a.SkillId;

        -- #8. nowe firmy
        INSERT INTO dbo.Companies (Name)
        SELECT DISTINCT b.Company
        FROM #batch b
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Companies c WHERE c.Name = b.Company);

        -- #9. insert nowych i update istniejacych ofert
        MERGE dbo.Offers AS t
        USING (
            SELECT b.*, c.Id AS CompanyId
            FROM #batch b
            JOIN dbo.Companies c ON c.Name = b.Company
        ) AS s
        ON t.Source = s.Source AND t.SourceOfferId = s.SourceOfferId
        WHEN MATCHED THEN UPDATE SET
            t.CompanyId           = s.CompanyId,
            t.SourceUrl           = s.SourceUrl,
            t.Title               = s.Title,
            t.Description         = s.Description,
            t.Location            = s.Location,
            t.WorkMode            = s.WorkMode,
            t.Seniority           = s.Seniority,
            t.SalaryMin           = s.SalaryMin,
            t.SalaryMax           = s.SalaryMax,
            t.SalaryCurrency      = s.SalaryCurrency,
            t.SalaryPeriod        = s.SalaryPeriod,
            t.SalaryMinNormalized = s.SalaryMinNormalized,
            t.SalaryMaxNormalized = s.SalaryMaxNormalized,
            t.PublishedAt         = s.PublishedAt,
            t.FetchedAt           = s.FetchedAt
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (CompanyId, Source, SourceOfferId, SourceUrl, Title, Description, Location, WorkMode,
                    Seniority, SalaryMin, SalaryMax, SalaryCurrency, SalaryPeriod, SalaryMinNormalized,
                    SalaryMaxNormalized, PublishedAt, FetchedAt)
            VALUES (s.CompanyId, s.Source, s.SourceOfferId, s.SourceUrl, s.Title, s.Description, s.Location, s.WorkMode,
                    s.Seniority, s.SalaryMin, s.SalaryMax, s.SalaryCurrency, s.SalaryPeriod, s.SalaryMinNormalized,
                    s.SalaryMaxNormalized, s.PublishedAt, s.FetchedAt)
        OUTPUT s.RawId, inserted.Id, $action INTO @map;

        -- #10. nowe skille do slownika (nieznane trafiaja do kategorii Other)
        INSERT INTO dbo.Skills (Name, Category)
        SELECT DISTINCT tg.SkillName, N'Other'
        FROM #tags tg
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Skills s WHERE s.Name = tg.SkillName);

        -- #11. odswiezenie powiazan oferta-skill
        DELETE os
        FROM dbo.OfferSkills os
        JOIN @map m ON m.OfferId = os.OfferId;

        INSERT INTO dbo.OfferSkills (OfferId, SkillId)
        SELECT DISTINCT m.OfferId, s.Id
        FROM #tags tg
        JOIN @map m       ON m.RawId = tg.RawId
        JOIN dbo.Skills s ON s.Name  = tg.SkillName;

        -- #11b. odswiezenie stawek: stare stawki przetworzonych ofert usuwamy, wstawiamy nowe
        DELETE os
        FROM dbo.OfferSalaries os
        JOIN @map m ON m.OfferId = os.OfferId;

        INSERT INTO dbo.OfferSalaries (OfferId, EmploymentType, SalaryMin, SalaryMax, SalaryCurrency,
                                       SalaryPeriod, SalaryMinNormalized, SalaryMaxNormalized)
        SELECT m.OfferId, s.EmploymentType, s.SalaryMin, s.SalaryMax, s.SalaryCurrency,
               s.SalaryPeriod, s.SalaryMinNormalized, s.SalaryMaxNormalized
        FROM #salaries s
        JOIN @map m ON m.RawId = s.RawId;

        -- #12. oznaczenie wierszy stagingu jako przetworzone (takze pominietych z #5,
        --      zeby nie byly czytane przy kazdym uruchomieniu; nowe pobranie i tak zeruje ProcessedAt).
        --      Bez wierszy, ktore scraper odswiezyl juz po starcie ETL: procedura przetworzyla
        --      ich stara tresc, wiec zostaja z ProcessedAt = NULL dla nastepnego uruchomienia.
        UPDATE r
        SET ProcessedAt = SYSUTCDATETIME()
        FROM stg.RawOffers r
        WHERE r.Id IN (SELECT RawId FROM @map UNION SELECT RawId FROM @skippedIds)
          AND r.FetchedAt < @etlStart;

        -- #12b. No Fluff Jobs: usuwamy oferty sprzed @nfjCutoff, czyli takie, ktorych nie bylo
        --       w @NfjKeepRuns ostatnich pelnych pobraniach albo ktorych zaden przebieg nie widzial
        --       przez @NfjMaxAgeHours (warunek 4 zgody NFJ). FavoriteOffers, OfferSkills i OfferSalaries
        --       usuwaja sie kaskadowo. Razem z nimi znika surowy JSON ze stagingu, zeby nie powstawalo
        --       archiwum ofert NFJ.
        --       O tym, czy scraper widzial oferte, decyduje stg.RawOffers.FetchedAt, a nie Offers.FetchedAt:
        --       gdy swiezy wiersz odpadnie w #5 (np. pusta firma), Offers.FetchedAt sie nie zmienia,
        --       a oferta wciaz jest na stronie.
        DELETE o
        FROM dbo.Offers o
        WHERE o.Source = N'nofluffjobs'
          AND o.FetchedAt < @nfjCutoff
          AND NOT EXISTS (
              SELECT 1
              FROM stg.RawOffers r
              WHERE r.Source = N'nofluffjobs'
                AND r.SourceOfferId = o.SourceOfferId
                AND r.FetchedAt >= @nfjCutoff
          );
        SET @expired = @@ROWCOUNT;

        DELETE FROM stg.RawOffers
        WHERE Source = N'nofluffjobs'
          AND FetchedAt < @nfjCutoff;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;

    -- #13. podsumowanie
    SELECT
        ISNULL(SUM(CASE WHEN Akcja = 'INSERT' THEN 1 ELSE 0 END), 0) AS NoweOferty,
        ISNULL(SUM(CASE WHEN Akcja = 'UPDATE' THEN 1 ELSE 0 END), 0) AS Zaktualizowane,
        @skipped                                                     AS Pominiete,
        @expired                                                     AS WygasleNfj
    FROM @map;
END;
