using Microsoft.EntityFrameworkCore.Migrations;
using RynekIT.Infrastructure.Persistence.Sql;

#nullable disable

namespace RynekIT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSolidJobsToEtl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ETL v3: obsluga SOLID.Jobs i wynagrodzenie w PLN miesiecznie
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV3));

            // przeliczenie wynagrodzen ofert z Remote OK, ktore juz sa w bazie (kurs jak w v3)
            migrationBuilder.Sql(@"
UPDATE dbo.Offers
SET SalaryMinNormalized = ROUND(SalaryMin * 3.8570 / 12, 2),
    SalaryMaxNormalized = ROUND(SalaryMax * 3.8570 / 12, 2)
WHERE SalaryCurrency = N'USD' AND SalaryPeriod = N'Year';
");

            // kwoty spoza sensownego zakresu (bledy w zrodle) nie ida do statystyk
            migrationBuilder.Sql(@"
UPDATE dbo.Offers
SET SalaryMinNormalized = NULL, SalaryMaxNormalized = NULL
WHERE SalaryMinNormalized < 1000 OR SalaryMaxNormalized < 1000
   OR SalaryMinNormalized > 200000 OR SalaryMaxNormalized > 200000;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV2));
            migrationBuilder.Sql("UPDATE dbo.Offers SET SalaryMinNormalized = NULL, SalaryMaxNormalized = NULL;");
        }
    }
}
