using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Byggevaernet.Shared.Analyser;

#nullable disable

namespace Byggevaernet.Api.Migrations
{
    /// <inheritdoc />
    public partial class TilfoejFund : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Fund",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnalyseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Beskrivelse = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Citat = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Sidenummer = table.Column<int>(type: "int", nullable: false),
                    SideId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Verificeret = table.Column<bool>(type: "bit", nullable: false),
                    Fundtype = table.Column<string>(type: "nvarchar(21)", maxLength: 21, nullable: false),
                    Fristtype = table.Column<int>(type: "int", nullable: true),
                    Haendelse = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Antal = table.Column<int>(type: "int", nullable: true),
                    Enhed = table.Column<int>(type: "int", nullable: true),
                    Forklaring = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fund", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Fund_Analyser_AnalyseId",
                        column: x => x.AnalyseId,
                        principalTable: "Analyser",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Fund_Sider_SideId",
                        column: x => x.SideId,
                        principalTable: "Sider",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Fund_AnalyseId",
                table: "Fund",
                column: "AnalyseId");

            migrationBuilder.CreateIndex(
                name: "IX_Fund_SideId",
                table: "Fund",
                column: "SideId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Fund");
        }
    }
}
