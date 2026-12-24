using Microsoft.EntityFrameworkCore.Migrations;
using RynekIT.Infrastructure.Persistence.Sql;

#nullable disable

namespace RynekIT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOfferSeniorityEtlV8 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Seniority",
                table: "Offers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV8));
            migrationBuilder.Sql("UPDATE stg.RawOffers SET ProcessedAt = NULL WHERE Source IN (N'nofluffjobs', N'solidjobs');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SqlScripts.Load(SqlScripts.ProcessRawOffersV7));
            migrationBuilder.Sql("UPDATE stg.RawOffers SET ProcessedAt = NULL WHERE Source = N'nofluffjobs';");
            
            migrationBuilder.DropColumn(
                name: "Seniority",
                table: "Offers");
        }
    }
}
