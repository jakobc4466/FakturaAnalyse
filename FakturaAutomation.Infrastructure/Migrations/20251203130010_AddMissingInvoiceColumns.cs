using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FakturaAutomation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMissingInvoiceColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "AmountOfGuest",
                table: "Invoices",
                newName: "AmountOfPeople");

            migrationBuilder.AddColumn<decimal>(
                name: "Difference",
                table: "Invoices",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "HigherAmount",
                table: "Invoices",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LowerAmount",
                table: "Invoices",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Difference",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "HigherAmount",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "LowerAmount",
                table: "Invoices");

            migrationBuilder.RenameColumn(
                name: "AmountOfPeople",
                table: "Invoices",
                newName: "AmountOfGuest");
        }
    }
}
