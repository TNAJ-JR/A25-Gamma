using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjoutPromotion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Promotions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DateDebut = table.Column<DateOnly>(type: "date", nullable: false),
                    DateFin = table.Column<DateOnly>(type: "date", nullable: false),
                    Texte = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Rabais = table.Column<double>(type: "float", nullable: false),
                    MaxParClient = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Promotions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ForeignDataPromotion",
                columns: table => new
                {
                    PromotionsId = table.Column<int>(type: "int", nullable: false),
                    foreignDatasId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ForeignDataPromotion", x => new { x.PromotionsId, x.foreignDatasId });
                    table.ForeignKey(
                        name: "FK_ForeignDataPromotion_ForeignData_foreignDatasId",
                        column: x => x.foreignDatasId,
                        principalTable: "ForeignData",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ForeignDataPromotion_Promotions_PromotionsId",
                        column: x => x.PromotionsId,
                        principalTable: "Promotions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ForeignDataPromotion_foreignDatasId",
                table: "ForeignDataPromotion",
                column: "foreignDatasId");

            migrationBuilder.CreateIndex(
                name: "IX_Promotions_DateDebut",
                table: "Promotions",
                column: "DateDebut");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ForeignDataPromotion");

            migrationBuilder.DropTable(
                name: "Promotions");
        }
    }
}
