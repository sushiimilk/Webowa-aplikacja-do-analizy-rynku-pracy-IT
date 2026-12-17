using Microsoft.EntityFrameworkCore.Migrations;
using RynekIT.Infrastructure.Persistence.Sql;

#nullable disable

namespace RynekIT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNoFluffJobsToEtl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // log przebiegow scrapera: ETL usuwa oferty NFJ tylko na podstawie pelnych pobran
            migrationBuilder.Sql("""
                CREATE TABLE stg.ScrapeRuns (
                    Id         int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ScrapeRuns PRIMARY KEY,
                    Source     nvarchar(50)      NOT NULL,
                    StartedAt  datetime2         NOT NULL CONSTRAINT DF_ScrapeRuns_StartedAt DEFAULT SYSUTCDATETIME(),
                    FinishedAt datetime2         NULL,
                    OfferCount int               NULL,
                    Completed  bit               NOT NULL CONSTRAINT DF_ScrapeRuns_Completed DEFAULT 0
                );
                CREATE INDEX IX_ScrapeRuns_Source_Completed_StartedAt
                    ON stg.ScrapeRuns (Source, Completed, StartedAt);
                """);

            // ETL v4: obsluga No Fluff Jobs, kurs EUR, aktualne kursy NBP (2026-12-01),
            // oznaczanie pominietych wierszy stagingu, usuwanie ofert NFJ spoza ostatnich pelnych pobran
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV4));

            // nowe kursy: wszystkie wiersze stagingu do ponownego przetworzenia
            // (po migracji: EXEC stg.usp_ProcessRawOffers)
            migrationBuilder.Sql("UPDATE stg.RawOffers SET ProcessedAt = NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV3));

            // v3 nie obsluguje No Fluff Jobs: usuwamy oferty NFJ i ich surowy JSON ze stagingu
            // (v3 by go nie przetworzyla, a zgoda NFJ nie pozwala go trzymac)
            migrationBuilder.Sql("DELETE FROM dbo.Offers WHERE Source = N'nofluffjobs';");
            migrationBuilder.Sql("DELETE FROM stg.RawOffers WHERE Source = N'nofluffjobs';");
            migrationBuilder.Sql("DROP TABLE IF EXISTS stg.ScrapeRuns;");
            migrationBuilder.Sql("UPDATE stg.RawOffers SET ProcessedAt = NULL;");
        }
    }
}
