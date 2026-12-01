CREATE OR ALTER PROCEDURE stg.usp_ProcessRawOffers
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- kurs sredni NBP do przeliczenia na PLN (zmiana kursu = nowa wersja procedury)
    DECLARE @UsdToPln decimal(9,4) = 3.8570;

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
      AND ISJSON(r.RawJson) = 1;

    -- #2b. SOLID.Jobs (stawka UoP, a gdy jej nie ma B2B; z salary albo secondarySalary)
    INSERT INTO #batch (RawId, Source, SourceOfferId, SourceUrl, Company, Title, Location, WorkMode,
                        SalaryMin, SalaryMax, SalaryCurrency, SalaryPeriod, EmploymentType,
                        PublishedAt, Description, FetchedAt, Tags)
    SELECT
        r.Id, r.Source, r.SourceOfferId, r.SourceUrl,
        LEFT(NULLIF(TRIM(j.Company), ''), 200),
        LEFT(NULLIF(TRIM(j.Title),   ''), 300),
        LEFT(loc.Location, 200),
        CASE WHEN j.IsRemote = 1 THEN N'Remote'
             WHEN j.IsHybrid = 1 THEN N'Hybrid'
             ELSE N'Onsite' END,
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
      AND ISJSON(r.RawJson) = 1;

    -- #3. odwrocone widelki
    UPDATE #batch
    SET SalaryMin = SalaryMax, SalaryMax = SalaryMin
    WHERE SalaryMin > SalaryMax;

    -- #4. wynagrodzenie w PLN miesiecznie (do statystyk)
    UPDATE b
    SET SalaryMinNormalized = ROUND(b.SalaryMin * c.Rate * p.Mul / p.Div, 2),
        SalaryMaxNormalized = ROUND(b.SalaryMax * c.Rate * p.Mul / p.Div, 2)
    FROM #batch b
    JOIN (VALUES (N'PLN', CAST(1 AS decimal(9,4))), (N'USD', @UsdToPln)) c (Currency, Rate)
        ON c.Currency = b.SalaryCurrency
    JOIN (VALUES (N'Month', 1, 1), (N'Year', 1, 12), (N'Hour', 168, 1)) p (Period, Mul, Div)
        ON p.Period = b.SalaryPeriod
    WHERE b.EmploymentType IS NULL OR b.EmploymentType = N'UoP';

    -- #4b. kwoty spoza sensownego zakresu (bledy w zrodle) nie ida do statystyk
    UPDATE #batch
    SET SalaryMinNormalized = NULL, SalaryMaxNormalized = NULL
    WHERE SalaryMinNormalized < 1000 OR SalaryMaxNormalized < 1000
       OR SalaryMinNormalized > 200000 OR SalaryMaxNormalized > 200000;

    -- #5. usuwanie ofert bez firmy lub bez tytulu
    DECLARE @skipped int;
    DELETE FROM #batch WHERE Company IS NULL OR Title IS NULL;
    SET @skipped = @@ROWCOUNT;

    -- #6. tagi na osobne wiersze (Remote OK: tablica tekstow, SOLID: tablica obiektow z polem name)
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
                    SalaryMin, SalaryMax, SalaryCurrency, SalaryPeriod, SalaryMinNormalized, SalaryMaxNormalized,
                    PublishedAt, FetchedAt)
            VALUES (s.CompanyId, s.Source, s.SourceOfferId, s.SourceUrl, s.Title, s.Description, s.Location, s.WorkMode,
                    s.SalaryMin, s.SalaryMax, s.SalaryCurrency, s.SalaryPeriod, s.SalaryMinNormalized, s.SalaryMaxNormalized,
                    s.PublishedAt, s.FetchedAt)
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

        -- #12. oznaczenie wierszy stagingu jako przetworzone
        UPDATE r
        SET ProcessedAt = SYSUTCDATETIME()
        FROM stg.RawOffers r
        JOIN @map m ON m.RawId = r.Id;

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
        @skipped                                                     AS Pominiete
    FROM @map;
END;
