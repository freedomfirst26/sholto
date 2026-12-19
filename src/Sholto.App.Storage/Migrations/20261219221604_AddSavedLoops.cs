using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sholto.App.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddSavedLoops : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "EndSecs",
                table: "Markers",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActiveLoop",
                table: "Markers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndSecs",
                table: "Markers");

            migrationBuilder.DropColumn(
                name: "IsActiveLoop",
                table: "Markers");
        }
    }
}
