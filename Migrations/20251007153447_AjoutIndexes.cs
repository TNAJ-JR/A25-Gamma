using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjoutIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Nom",
                table: "CarteJeux",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_CoutManaNormalise",
                table: "CarteJeux",
                column: "CoutManaNormalise");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_Force",
                table: "CarteJeux",
                column: "Force");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_Loyaute",
                table: "CarteJeux",
                column: "Loyaute");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_Nom",
                table: "CarteJeux",
                column: "Nom");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_Prix",
                table: "CarteJeux",
                column: "Prix");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_Resistance",
                table: "CarteJeux",
                column: "Resistance");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CarteJeux_CoutManaNormalise",
                table: "CarteJeux");

            migrationBuilder.DropIndex(
                name: "IX_CarteJeux_Force",
                table: "CarteJeux");

            migrationBuilder.DropIndex(
                name: "IX_CarteJeux_Loyaute",
                table: "CarteJeux");

            migrationBuilder.DropIndex(
                name: "IX_CarteJeux_Nom",
                table: "CarteJeux");

            migrationBuilder.DropIndex(
                name: "IX_CarteJeux_Prix",
                table: "CarteJeux");

            migrationBuilder.DropIndex(
                name: "IX_CarteJeux_Resistance",
                table: "CarteJeux");

            migrationBuilder.AlterColumn<string>(
                name: "Nom",
                table: "CarteJeux",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);
        }
    }
}
