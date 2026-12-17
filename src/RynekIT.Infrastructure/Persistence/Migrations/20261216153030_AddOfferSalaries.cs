using Microsoft.EntityFrameworkCore.Migrations;
using RynekIT.Infrastructure.Persistence.Sql;

#nullable disable

namespace RynekIT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOfferSalaries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OfferSalaries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfferId = table.Column<int>(type: "int", nullable: false),
                    EmploymentType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SalaryMin = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    SalaryMax = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    SalaryCurrency = table.Column<string>(type: "nchar(3)", fixedLength: true, maxLength: 3, nullable: true),
                    SalaryPeriod = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SalaryMinNormalized = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    SalaryMaxNormalized = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfferSalaries", x => x.Id);
                    table.CheckConstraint("CK_OfferSalaries_SalaryNormalizedRange", "[SalaryMinNormalized] IS NULL OR [SalaryMaxNormalized] IS NULL OR [SalaryMinNormalized] <= [SalaryMaxNormalized]");
                    table.CheckConstraint("CK_OfferSalaries_SalaryRange", "[SalaryMin] IS NULL OR [SalaryMax] IS NULL OR [SalaryMin] <= [SalaryMax]");
                    table.ForeignKey(
                        name: "FK_OfferSalaries_Offers_OfferId",
                        column: x => x.OfferId,
                        principalTable: "Offers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OfferSalaries_OfferId_EmploymentType",
                table: "OfferSalaries",
                columns: new[] { "OfferId", "EmploymentType" },
                unique: true,
                filter: "[EmploymentType] IS NOT NULL");

            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV5));

            migrationBuilder.Sql("UPDATE stg.RawOffers SET ProcessedAt = NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV4));

            migrationBuilder.DropTable(
                name: "OfferSalaries");

            // v4 liczy kolumny Salary*Normalized w Offers inaczej niz v5 (np. dla Remote OK),
            // wiec wszystkie wiersze stagingu do ponownego przetworzenia (po cofnieciu: EXEC stg.usp_ProcessRawOffers)
            migrationBuilder.Sql("UPDATE stg.RawOffers SET ProcessedAt = NULL;");
        }
    }
}
