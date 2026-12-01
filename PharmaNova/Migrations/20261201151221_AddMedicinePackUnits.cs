using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmaNova.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicinePackUnits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StripsPerBox",
                table: "Medicines",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UnitsPerStrip",
                table: "Medicines",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StripsPerBox",
                table: "Medicines");

            migrationBuilder.DropColumn(
                name: "UnitsPerStrip",
                table: "Medicines");
        }
    }
}
