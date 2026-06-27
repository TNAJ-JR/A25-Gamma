using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjoutDerniereAdresseLivraisonClient : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DerniereAdresseLivraisonId",
                table: "Clients",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clients_DerniereAdresseLivraisonId",
                table: "Clients",
                column: "DerniereAdresseLivraisonId");

            migrationBuilder.AddForeignKey(
                name: "FK_Clients_Adresses_DerniereAdresseLivraisonId",
                table: "Clients",
                column: "DerniereAdresseLivraisonId",
                principalTable: "Adresses",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clients_Adresses_DerniereAdresseLivraisonId",
                table: "Clients");

            migrationBuilder.DropIndex(
                name: "IX_Clients_DerniereAdresseLivraisonId",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "DerniereAdresseLivraisonId",
                table: "Clients");
        }
    }
}
