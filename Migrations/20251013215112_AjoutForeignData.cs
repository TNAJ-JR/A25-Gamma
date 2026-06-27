using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjoutForeignData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CarteJeux_Langues_LangueId",
                table: "CarteJeux");

            migrationBuilder.AlterColumn<string>(
                name: "TypeComplet",
                table: "CarteJeux",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<int>(
                name: "LangueId",
                table: "CarteJeux",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateTable(
                name: "ForeignData",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NomCarte = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TexteCarte = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LangueId = table.Column<int>(type: "int", nullable: false),
                    multiverseId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    scryfallId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TypeComplet = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CarteJeuId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ForeignData", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ForeignData_CarteJeux_CarteJeuId",
                        column: x => x.CarteJeuId,
                        principalTable: "CarteJeux",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ForeignData_Langues_LangueId",
                        column: x => x.LangueId,
                        principalTable: "Langues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ForeignData_CarteJeuId",
                table: "ForeignData",
                column: "CarteJeuId");

            migrationBuilder.CreateIndex(
                name: "IX_ForeignData_LangueId",
                table: "ForeignData",
                column: "LangueId");

            migrationBuilder.AddForeignKey(
                name: "FK_CarteJeux_Langues_LangueId",
                table: "CarteJeux",
                column: "LangueId",
                principalTable: "Langues",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CarteJeux_Langues_LangueId",
                table: "CarteJeux");

            migrationBuilder.DropTable(
                name: "ForeignData");

            migrationBuilder.AlterColumn<string>(
                name: "TypeComplet",
                table: "CarteJeux",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "LangueId",
                table: "CarteJeux",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CarteJeux_Langues_LangueId",
                table: "CarteJeux",
                column: "LangueId",
                principalTable: "Langues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
