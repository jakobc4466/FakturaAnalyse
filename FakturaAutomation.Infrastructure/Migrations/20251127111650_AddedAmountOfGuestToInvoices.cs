using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FakturaAutomation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddedAmountOfGuestToInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AmountOfGuest",
                table: "Invoices",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AmountOfGuest",
                table: "Invoices");
        }
    }
}
