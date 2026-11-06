using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Byggevaernet.Api.Migrations
{
    /// <inheritdoc />
    public partial class TilfoejDokumentmodel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Dokumenter",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Navn = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Kategori = table.Column<int>(type: "int", nullable: false),
                    Filstoerrelse = table.Column<long>(type: "bigint", nullable: false),
                    Uploadet = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AntalSider = table.Column<int>(type: "int", nullable: false),
                    Analysegrundlag = table.Column<int>(type: "int", nullable: false),
                    ByggeprojektId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dokumenter", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dokumenter_Byggeprojekter_ByggeprojektId",
                        column: x => x.ByggeprojektId,
                        principalTable: "Byggeprojekter",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DokumentFiler",
                columns: table => new
                {
                    DokumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Indhold = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DokumentFiler", x => x.DokumentId);
                    table.ForeignKey(
                        name: "FK_DokumentFiler_Dokumenter_DokumentId",
                        column: x => x.DokumentId,
                        principalTable: "Dokumenter",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Sider",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DokumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sidenummer = table.Column<int>(type: "int", nullable: false),
                    Tekst = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sider", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sider_Dokumenter_DokumentId",
                        column: x => x.DokumentId,
                        principalTable: "Dokumenter",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Dokumenter_ByggeprojektId",
                table: "Dokumenter",
                column: "ByggeprojektId");

            migrationBuilder.CreateIndex(
                name: "IX_Sider_DokumentId_Sidenummer",
                table: "Sider",
                columns: new[] { "DokumentId", "Sidenummer" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DokumentFiler");

            migrationBuilder.DropTable(
                name: "Sider");

            migrationBuilder.DropTable(
                name: "Dokumenter");
        }
    }
}
