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
            // ETL v4: obsluga No Fluff Jobs, kurs EUR, aktualne kursy NBP (2026-12-01),
            // oznaczanie pominietych wierszy stagingu, tylko ostatnie pobranie NFJ
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV4));

            // nowe kursy: wszystkie wiersze stagingu do ponownego przetworzenia
            // (po migracji: EXEC stg.usp_ProcessRawOffers)
            migrationBuilder.Sql("UPDATE stg.RawOffers SET ProcessedAt = NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV3));

            // v3 nie obsluguje No Fluff Jobs
            migrationBuilder.Sql("DELETE FROM dbo.Offers WHERE Source = N'nofluffjobs';");
            migrationBuilder.Sql("UPDATE stg.RawOffers SET ProcessedAt = NULL;");
        }
    }
}
