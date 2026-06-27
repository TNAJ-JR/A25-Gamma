using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCommandesAjoutAdresseId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AdresseId",
                table: "Commandes",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Commandes_AdresseId",
                table: "Commandes",
                column: "AdresseId");

            migrationBuilder.AddForeignKey(
                name: "FK_Commandes_Adresses_AdresseId",
                table: "Commandes",
                column: "AdresseId",
                principalTable: "Adresses",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Commandes_Adresses_AdresseId",
                table: "Commandes");

            migrationBuilder.DropIndex(
                name: "IX_Commandes_AdresseId",
                table: "Commandes");

            migrationBuilder.DropColumn(
                name: "AdresseId",
                table: "Commandes");
        }
    }
}
