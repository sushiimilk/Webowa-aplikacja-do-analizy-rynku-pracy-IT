using Microsoft.EntityFrameworkCore.Migrations;
using RynekIT.Infrastructure.Persistence.Sql;

#nullable disable

namespace RynekIT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SalaryStatsByContract : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ETL v7: Salary*Normalized w dbo.Offers tylko dla UoP (Remote OK juz nie)
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV7));

            // oferty Remote OK przetworzone przez v6 maja kwoty znormalizowane, v7 by ich nie wypelnila
            migrationBuilder.Sql(
                "UPDATE dbo.Offers SET SalaryMinNormalized = NULL, SalaryMaxNormalized = NULL WHERE Source = N'remoteok';");

            // widok ze statystykami wynagrodzen osobno dla UoP i B2B (na podstawie dbo.OfferSalaries)
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.SalaryStatsByContract));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_SalaryStatsByContract;");

            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV6));

            // v6 normalizuje stawki Remote OK, wiec wszystkie wiersze stagingu do ponownego przetworzenia
            // (po cofnieciu: EXEC stg.usp_ProcessRawOffers)
            migrationBuilder.Sql("UPDATE stg.RawOffers SET ProcessedAt = NULL;");
        }
    }
}
