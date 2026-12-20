using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sholto.App.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddVocalRegionEdits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VocalRegionEdits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TrackId = table.Column<string>(type: "TEXT", nullable: false),
                    StartSec = table.Column<double>(type: "REAL", nullable: false),
                    EndSec = table.Column<double>(type: "REAL", nullable: false),
                    Kind = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocalRegionEdits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VocalRegionEdits_Tracks_TrackId",
                        column: x => x.TrackId,
                        principalTable: "Tracks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VocalRegionEdits_TrackId",
                table: "VocalRegionEdits",
                column: "TrackId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VocalRegionEdits");
        }
    }
}
