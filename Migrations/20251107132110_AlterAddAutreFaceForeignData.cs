using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AlterAddAutreFaceForeignData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.AddColumn<int>(
                name: "AutreFaceId",
                table: "ForeignData",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EstCoteFace",
                table: "ForeignData",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_ForeignData_AutreFaceId",
                table: "ForeignData",
                column: "AutreFaceId");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_UUID",
                table: "CarteJeux",
                column: "UUID");

            migrationBuilder.AddForeignKey(
                name: "FK_ForeignData_ForeignData_AutreFaceId",
                table: "ForeignData",
                column: "AutreFaceId",
                principalTable: "ForeignData",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ForeignData_ForeignData_AutreFaceId",
                table: "ForeignData");

            migrationBuilder.DropIndex(
                name: "IX_ForeignData_AutreFaceId",
                table: "ForeignData");

            migrationBuilder.DropIndex(
                name: "IX_CarteJeux_UUID",
                table: "CarteJeux");

            migrationBuilder.DropColumn(
                name: "AutreFaceId",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "EstCoteFace",
                table: "ForeignData");

            migrationBuilder.CreateTable(
                name: "Paniers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Paniers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Paniers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PaniersLignes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CarteId = table.Column<int>(type: "int", nullable: false),
                    PanierId = table.Column<int>(type: "int", nullable: false),
                    PrixUnitaire = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Quantite = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaniersLignes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaniersLignes_InventaireCartes_CarteId",
                        column: x => x.CarteId,
                        principalTable: "InventaireCartes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PaniersLignes_Paniers_PanierId",
                        column: x => x.PanierId,
                        principalTable: "Paniers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Paniers_UserId",
                table: "Paniers",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaniersLignes_CarteId",
                table: "PaniersLignes",
                column: "CarteId");

            migrationBuilder.CreateIndex(
                name: "IX_PaniersLignes_PanierId",
                table: "PaniersLignes",
                column: "PanierId");
        }
    }
}
