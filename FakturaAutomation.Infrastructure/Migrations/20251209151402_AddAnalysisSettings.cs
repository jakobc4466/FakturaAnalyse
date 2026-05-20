using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FakturaAutomation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAnalysisSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            

            migrationBuilder.CreateTable(
                name: "AnalysisSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcceptedValueCount = table.Column<int>(type: "int", nullable: false),
                    AcceptedValuesCsv = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RequireInterval = table.Column<bool>(type: "bit", nullable: false),
                    ToleranceAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TolerancePercentage = table.Column<decimal>(type: "decimal(18,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalysisSettings", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnalysisSettings");

            migrationBuilder.DropColumn(
                name: "FileName",
                table: "Invoices");
        }
    }
}
