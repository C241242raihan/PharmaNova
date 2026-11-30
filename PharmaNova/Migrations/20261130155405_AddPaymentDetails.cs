using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmaNova.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BkashNumber",
                table: "ShopSettings",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NagadNumber",
                table: "ShopSettings",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentQrPath",
                table: "ShopSettings",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentReference",
                table: "Sales",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BkashNumber",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "NagadNumber",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "PaymentQrPath",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "PaymentReference",
                table: "Sales");
        }
    }
}
