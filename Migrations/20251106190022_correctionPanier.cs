using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class correctionPanier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Paniers_AspNetUsers_UserId",
                table: "Paniers");

            migrationBuilder.DropForeignKey(
                name: "FK_PaniersLignes_InventaireCartes_CarteId",
                table: "PaniersLignes");

            migrationBuilder.DropForeignKey(
                name: "FK_PaniersLignes_Paniers_PanierId",
                table: "PaniersLignes");

            migrationBuilder.DropIndex(
                name: "IX_Paniers_UserId",
                table: "Paniers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PaniersLignes",
                table: "PaniersLignes");

            migrationBuilder.DropIndex(
                name: "IX_PaniersLignes_CarteId",
                table: "PaniersLignes");

            migrationBuilder.RenameTable(
                name: "PaniersLignes",
                newName: "PanierLignes");

            migrationBuilder.RenameColumn(
                name: "CarteId",
                table: "PanierLignes",
                newName: "ForeignDataId");

            migrationBuilder.RenameIndex(
                name: "IX_PaniersLignes_PanierId",
                table: "PanierLignes",
                newName: "IX_PanierLignes_PanierId");

            migrationBuilder.AddColumn<int>(
                name: "PanierId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConditionId",
                table: "PanierLignes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "EstFoil",
                table: "PanierLignes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "LigneId",
                table: "PanierLignes",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NomCarte",
                table: "PanierLignes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NumeroCarte",
                table: "PanierLignes",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UrlImage",
                table: "PanierLignes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PanierLignes",
                table: "PanierLignes",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Paniers_UserId",
                table: "Paniers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_PanierId",
                table: "AspNetUsers",
                column: "PanierId");

            migrationBuilder.CreateIndex(
                name: "IX_PanierLignes_ForeignDataId_NumeroCarte_EstFoil_ConditionId",
                table: "PanierLignes",
                columns: new[] { "ForeignDataId", "NumeroCarte", "EstFoil", "ConditionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PanierLignes_LigneId",
                table: "PanierLignes",
                column: "LigneId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Paniers_PanierId",
                table: "AspNetUsers",
                column: "PanierId",
                principalTable: "Paniers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PanierLignes_Paniers_PanierId",
                table: "PanierLignes",
                column: "PanierId",
                principalTable: "Paniers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Paniers_AspNetUsers_UserId",
                table: "Paniers",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Paniers_PanierId",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_PanierLignes_Paniers_PanierId",
                table: "PanierLignes");

            migrationBuilder.DropForeignKey(
                name: "FK_Paniers_AspNetUsers_UserId",
                table: "Paniers");

            migrationBuilder.DropIndex(
                name: "IX_Paniers_UserId",
                table: "Paniers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_PanierId",
                table: "AspNetUsers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PanierLignes",
                table: "PanierLignes");

            migrationBuilder.DropIndex(
                name: "IX_PanierLignes_ForeignDataId_NumeroCarte_EstFoil_ConditionId",
                table: "PanierLignes");

            migrationBuilder.DropIndex(
                name: "IX_PanierLignes_LigneId",
                table: "PanierLignes");

            migrationBuilder.DropColumn(
                name: "PanierId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ConditionId",
                table: "PanierLignes");

            migrationBuilder.DropColumn(
                name: "EstFoil",
                table: "PanierLignes");

            migrationBuilder.DropColumn(
                name: "LigneId",
                table: "PanierLignes");

            migrationBuilder.DropColumn(
                name: "NomCarte",
                table: "PanierLignes");

            migrationBuilder.DropColumn(
                name: "NumeroCarte",
                table: "PanierLignes");

            migrationBuilder.DropColumn(
                name: "UrlImage",
                table: "PanierLignes");

            migrationBuilder.RenameTable(
                name: "PanierLignes",
                newName: "PaniersLignes");

            migrationBuilder.RenameColumn(
                name: "ForeignDataId",
                table: "PaniersLignes",
                newName: "CarteId");

            migrationBuilder.RenameIndex(
                name: "IX_PanierLignes_PanierId",
                table: "PaniersLignes",
                newName: "IX_PaniersLignes_PanierId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PaniersLignes",
                table: "PaniersLignes",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Paniers_UserId",
                table: "Paniers",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaniersLignes_CarteId",
                table: "PaniersLignes",
                column: "CarteId");

            migrationBuilder.AddForeignKey(
                name: "FK_Paniers_AspNetUsers_UserId",
                table: "Paniers",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PaniersLignes_InventaireCartes_CarteId",
                table: "PaniersLignes",
                column: "CarteId",
                principalTable: "InventaireCartes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PaniersLignes_Paniers_PanierId",
                table: "PaniersLignes",
                column: "PanierId",
                principalTable: "Paniers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
