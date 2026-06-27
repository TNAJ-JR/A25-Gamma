using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class CorrectionTableEmployeEtCommande : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

            migrationBuilder.AddColumn<int>(
                name: "EmployeId",
                table: "Commandes",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Commandes_EmployeId",
                table: "Commandes",
                column: "EmployeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Commandes_Employes_EmployeId",
                table: "Commandes",
                column: "EmployeId",
                principalTable: "Employes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Commandes_Employes_EmployeId",
                table: "Commandes");

            migrationBuilder.DropIndex(
                name: "IX_Commandes_EmployeId",
                table: "Commandes");

            migrationBuilder.DropColumn(
                name: "EmployeId",
                table: "Commandes");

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
    }
}
