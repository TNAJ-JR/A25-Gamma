using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjoutDernierEmployeCommande : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DernierEmployeId",
                table: "Commandes",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Commandes_DernierEmployeId",
                table: "Commandes",
                column: "DernierEmployeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Commandes_AspNetUsers_DernierEmployeId",
                table: "Commandes",
                column: "DernierEmployeId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Commandes_AspNetUsers_DernierEmployeId",
                table: "Commandes");

            migrationBuilder.DropIndex(
                name: "IX_Commandes_DernierEmployeId",
                table: "Commandes");

            migrationBuilder.DropColumn(
                name: "DernierEmployeId",
                table: "Commandes");
        }
    }
}
