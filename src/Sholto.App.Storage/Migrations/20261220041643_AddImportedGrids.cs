using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sholto.App.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddImportedGrids : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ImportedGrids",
                columns: table => new
                {
                    TrackId = table.Column<string>(type: "TEXT", nullable: false),
                    Bpm = table.Column<double>(type: "REAL", nullable: false),
                    DownbeatSec = table.Column<double>(type: "REAL", nullable: false),
                    ImportedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportedGrids", x => x.TrackId);
                    table.ForeignKey(
                        name: "FK_ImportedGrids_Tracks_TrackId",
                        column: x => x.TrackId,
                        principalTable: "Tracks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImportedGrids");
        }
    }
}
