CREATE OR ALTER VIEW dbo.vw_SalaryStatsByContract
AS
-- Statystyki wynagrodzen osobno dla UoP (Permanent) i B2B, w PLN miesiecznie, dla strony /statystyki.
-- Zawsze dwa wiersze (Permanent, B2B); gdy brak stawek danego typu: OfferCount = 0, kwoty NULL.
-- Na oferte bierzemy srodek widelek (min + max) / 2, a gdy jest tylko jedna granica - te granice
-- (tak samo jak dotychczasowa mediana w backendzie).
-- Remote OK (typ umowy NULL), zlecenia i staze tu nie wchodza (ustalenie zespolu).
-- Kwoty spoza 1000-200000 PLN/mies. ETL zostawia jako NULL, wiec tez sie nie licza.
-- Oferta z dwiema stawkami (UoP i B2B) liczy sie w obu grupach.
WITH Midpoints AS (
    SELECT
        os.EmploymentType,
        (COALESCE(os.SalaryMinNormalized, os.SalaryMaxNormalized)
         + COALESCE(os.SalaryMaxNormalized, os.SalaryMinNormalized)) / 2 AS Midpoint
    FROM dbo.OfferSalaries os
    WHERE os.EmploymentType IN (N'Permanent', N'B2B')
      AND (os.SalaryMinNormalized IS NOT NULL OR os.SalaryMaxNormalized IS NOT NULL)
),
Stats AS (
    SELECT DISTINCT
        EmploymentType,
        COUNT(*) OVER (PARTITION BY EmploymentType) AS OfferCount,
        PERCENTILE_CONT(0.25) WITHIN GROUP (ORDER BY Midpoint) OVER (PARTITION BY EmploymentType) AS Q1,
        PERCENTILE_CONT(0.50) WITHIN GROUP (ORDER BY Midpoint) OVER (PARTITION BY EmploymentType) AS Q2,
        PERCENTILE_CONT(0.75) WITHIN GROUP (ORDER BY Midpoint) OVER (PARTITION BY EmploymentType) AS Q3
    FROM Midpoints
)
SELECT
    t.EmploymentType,
    ISNULL(s.OfferCount, 0)                       AS OfferCount,
    CAST(ROUND(s.Q1, 0) AS decimal(12,0))         AS LowerQuartileSalary,
    CAST(ROUND(s.Q2, 0) AS decimal(12,0))         AS MedianSalary,
    CAST(ROUND(s.Q3, 0) AS decimal(12,0))         AS UpperQuartileSalary,
    CAST(N'PLN' AS nchar(3))                      AS SalaryCurrency
FROM (VALUES (N'Permanent'), (N'B2B')) t (EmploymentType)
LEFT JOIN Stats s ON s.EmploymentType = t.EmploymentType;
