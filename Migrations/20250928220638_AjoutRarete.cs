using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjoutRarete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rarete",
                table: "CarteJeux");

            migrationBuilder.AddColumn<int>(
                name: "RareteId",
                table: "CarteJeux",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_RareteId",
                table: "CarteJeux",
                column: "RareteId");

            migrationBuilder.AddForeignKey(
                name: "FK_CarteJeux_Raretes_RareteId",
                table: "CarteJeux",
                column: "RareteId",
                principalTable: "Raretes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CarteJeux_Raretes_RareteId",
                table: "CarteJeux");

            migrationBuilder.DropIndex(
                name: "IX_CarteJeux_RareteId",
                table: "CarteJeux");

            migrationBuilder.DropColumn(
                name: "RareteId",
                table: "CarteJeux");

            migrationBuilder.AddColumn<string>(
                name: "Rarete",
                table: "CarteJeux",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
