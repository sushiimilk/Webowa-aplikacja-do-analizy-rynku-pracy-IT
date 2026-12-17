using Microsoft.EntityFrameworkCore.Migrations;
using RynekIT.Infrastructure.Persistence.Sql;

#nullable disable

namespace RynekIT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSalaryStatsView : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // widok ze statystykami wynagrodzen osobno dla UoP i B2B (na podstawie dbo.OfferSalaries)
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.SalaryStatsByContract));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_SalaryStatsByContract;");
        }
    }
}
