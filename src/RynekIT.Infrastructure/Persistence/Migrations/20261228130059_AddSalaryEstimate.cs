using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RynekIT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSalaryEstimate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "SalaryEstimateNormalized",
                table: "OfferSalaries",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_OfferSalaries_EstimateOnlyWhenHidden",
                table: "OfferSalaries",
                sql: "[SalaryEstimateNormalized] IS NULL OR ([SalaryMin] IS NULL AND [SalaryMax] IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OfferSalaries_EstimateOnlyWhenHidden",
                table: "OfferSalaries");

            migrationBuilder.DropColumn(
                name: "SalaryEstimateNormalized",
                table: "OfferSalaries");
        }
    }
}
