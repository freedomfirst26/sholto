using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sholto.App.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddSetLists : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SetLists",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false, collation: "NOCASE"),
                    Revision = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetLists", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VocalDetections",
                columns: table => new
                {
                    TrackId = table.Column<string>(type: "TEXT", nullable: false),
                    Regions = table.Column<string>(type: "TEXT", nullable: false),
                    FileMtime = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocalDetections", x => x.TrackId);
                    table.ForeignKey(
                        name: "FK_VocalDetections_Tracks_TrackId",
                        column: x => x.TrackId,
                        principalTable: "Tracks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SetListEntries",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    SetListId = table.Column<string>(type: "TEXT", nullable: false),
                    TrackId = table.Column<string>(type: "TEXT", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetListEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SetListEntries_SetLists_SetListId",
                        column: x => x.SetListId,
                        principalTable: "SetLists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SetListEntries_Tracks_TrackId",
                        column: x => x.TrackId,
                        principalTable: "Tracks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SetListJoins",
                columns: table => new
                {
                    FromEntryId = table.Column<string>(type: "TEXT", nullable: false),
                    ToEntryId = table.Column<string>(type: "TEXT", nullable: false),
                    FromBar = table.Column<int>(type: "INTEGER", nullable: false),
                    ToBar = table.Column<int>(type: "INTEGER", nullable: false),
                    Length = table.Column<string>(type: "TEXT", nullable: false),
                    StemMove = table.Column<string>(type: "TEXT", nullable: false),
                    OutDrums = table.Column<bool>(type: "INTEGER", nullable: false),
                    OutVocals = table.Column<bool>(type: "INTEGER", nullable: false),
                    OutInstrumental = table.Column<bool>(type: "INTEGER", nullable: false),
                    InDrums = table.Column<bool>(type: "INTEGER", nullable: false),
                    InVocals = table.Column<bool>(type: "INTEGER", nullable: false),
                    InInstrumental = table.Column<bool>(type: "INTEGER", nullable: false),
                    FromSec = table.Column<double>(type: "REAL", nullable: false),
                    ToSec = table.Column<double>(type: "REAL", nullable: false),
                    FromBpm = table.Column<double>(type: "REAL", nullable: false),
                    ToBpm = table.Column<double>(type: "REAL", nullable: false),
                    Note = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false, defaultValue: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetListJoins", x => new { x.FromEntryId, x.ToEntryId });
                    table.ForeignKey(
                        name: "FK_SetListJoins_SetListEntries_FromEntryId",
                        column: x => x.FromEntryId,
                        principalTable: "SetListEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SetListJoins_SetListEntries_ToEntryId",
                        column: x => x.ToEntryId,
                        principalTable: "SetListEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SetListEntries_SetListId_Position",
                table: "SetListEntries",
                columns: new[] { "SetListId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_SetListEntries_TrackId",
                table: "SetListEntries",
                column: "TrackId");

            migrationBuilder.CreateIndex(
                name: "IX_SetListJoins_ToEntryId",
                table: "SetListJoins",
                column: "ToEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_SetLists_Name",
                table: "SetLists",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SetListJoins");

            migrationBuilder.DropTable(
                name: "VocalDetections");

            migrationBuilder.DropTable(
                name: "SetListEntries");

            migrationBuilder.DropTable(
                name: "SetLists");
        }
    }
}
