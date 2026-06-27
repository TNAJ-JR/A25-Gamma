using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjoutInventaireCarteEtModifCarteJeu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CarteJeux_Conditions_ConditionId",
                table: "CarteJeux");

            migrationBuilder.DropIndex(
                name: "IX_CarteJeux_ConditionId",
                table: "CarteJeux");

            migrationBuilder.DropIndex(
                name: "IX_CarteJeux_Prix",
                table: "CarteJeux");

            migrationBuilder.DropColumn(
                name: "multiverseId",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "scryfallId",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "ConditionId",
                table: "CarteJeux");

            migrationBuilder.DropColumn(
                name: "EstFoil",
                table: "CarteJeux");

            migrationBuilder.DropColumn(
                name: "MaxParClient",
                table: "CarteJeux");

            migrationBuilder.DropColumn(
                name: "Prix",
                table: "CarteJeux");

            migrationBuilder.DropColumn(
                name: "multiverseId",
                table: "CarteJeux");

            migrationBuilder.RenameColumn(
                name: "scryfallId",
                table: "CarteJeux",
                newName: "UrlImage");

            migrationBuilder.AddColumn<bool>(
                name: "AFoil",
                table: "ForeignData",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ANonFoil",
                table: "ForeignData",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MaxClientFoil",
                table: "ForeignData",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MaxClientNonFoil",
                table: "ForeignData",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "PrixFoil",
                table: "ForeignData",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "PrixNonFoil",
                table: "ForeignData",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UUID",
                table: "ForeignData",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UrlImage",
                table: "ForeignData",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "UUID",
                table: "CarteJeux",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateTable(
                name: "Inventaires",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EstMagasin = table.Column<bool>(type: "bit", nullable: false),
                    AdresseId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inventaires", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Inventaires_Adresses_AdresseId",
                        column: x => x.AdresseId,
                        principalTable: "Adresses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InventaireCartes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Quantite = table.Column<int>(type: "int", nullable: false),
                    EstFoil = table.Column<bool>(type: "bit", nullable: false),
                    ConditionId = table.Column<int>(type: "int", nullable: false),
                    ForeignDataId = table.Column<int>(type: "int", nullable: false),
                    InventaireId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventaireCartes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InventaireCartes_Conditions_ConditionId",
                        column: x => x.ConditionId,
                        principalTable: "Conditions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InventaireCartes_ForeignData_ForeignDataId",
                        column: x => x.ForeignDataId,
                        principalTable: "ForeignData",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InventaireCartes_Inventaires_InventaireId",
                        column: x => x.InventaireId,
                        principalTable: "Inventaires",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ForeignData_NomCarte",
                table: "ForeignData",
                column: "NomCarte");

            migrationBuilder.CreateIndex(
                name: "IX_ForeignData_PrixFoil",
                table: "ForeignData",
                column: "PrixFoil");

            migrationBuilder.CreateIndex(
                name: "IX_ForeignData_PrixNonFoil",
                table: "ForeignData",
                column: "PrixNonFoil");

            migrationBuilder.CreateIndex(
                name: "IX_ForeignData_UUID",
                table: "ForeignData",
                column: "UUID");

            migrationBuilder.CreateIndex(
                name: "IX_InventaireCartes_ConditionId",
                table: "InventaireCartes",
                column: "ConditionId");

            migrationBuilder.CreateIndex(
                name: "IX_InventaireCartes_EstFoil",
                table: "InventaireCartes",
                column: "EstFoil");

            migrationBuilder.CreateIndex(
                name: "IX_InventaireCartes_ForeignDataId",
                table: "InventaireCartes",
                column: "ForeignDataId");

            migrationBuilder.CreateIndex(
                name: "IX_InventaireCartes_ForeignDataId_ConditionId",
                table: "InventaireCartes",
                columns: new[] { "ForeignDataId", "ConditionId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventaireCartes_ForeignDataId_EstFoil",
                table: "InventaireCartes",
                columns: new[] { "ForeignDataId", "EstFoil" });

            migrationBuilder.CreateIndex(
                name: "IX_InventaireCartes_InventaireId",
                table: "InventaireCartes",
                column: "InventaireId");

            migrationBuilder.CreateIndex(
                name: "IX_InventaireCartes_InventaireId_ConditionId",
                table: "InventaireCartes",
                columns: new[] { "InventaireId", "ConditionId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventaireCartes_InventaireId_EstFoil",
                table: "InventaireCartes",
                columns: new[] { "InventaireId", "EstFoil" });

            migrationBuilder.CreateIndex(
                name: "IX_InventaireCartes_InventaireId_ForeignDataId",
                table: "InventaireCartes",
                columns: new[] { "InventaireId", "ForeignDataId" });

            migrationBuilder.CreateIndex(
                name: "IX_Inventaires_AdresseId",
                table: "Inventaires",
                column: "AdresseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InventaireCartes");

            migrationBuilder.DropTable(
                name: "Inventaires");

            migrationBuilder.DropIndex(
                name: "IX_ForeignData_NomCarte",
                table: "ForeignData");

            migrationBuilder.DropIndex(
                name: "IX_ForeignData_PrixFoil",
                table: "ForeignData");

            migrationBuilder.DropIndex(
                name: "IX_ForeignData_PrixNonFoil",
                table: "ForeignData");

            migrationBuilder.DropIndex(
                name: "IX_ForeignData_UUID",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "AFoil",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "ANonFoil",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "MaxClientFoil",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "MaxClientNonFoil",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "PrixFoil",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "PrixNonFoil",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "UUID",
                table: "ForeignData");

            migrationBuilder.DropColumn(
                name: "UrlImage",
                table: "ForeignData");

            migrationBuilder.RenameColumn(
                name: "UrlImage",
                table: "CarteJeux",
                newName: "scryfallId");

            migrationBuilder.AddColumn<string>(
                name: "multiverseId",
                table: "ForeignData",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "scryfallId",
                table: "ForeignData",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UUID",
                table: "CarteJeux",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(36)",
                oldMaxLength: 36);

            migrationBuilder.AddColumn<int>(
                name: "ConditionId",
                table: "CarteJeux",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "EstFoil",
                table: "CarteJeux",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MaxParClient",
                table: "CarteJeux",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "Prix",
                table: "CarteJeux",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "multiverseId",
                table: "CarteJeux",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_ConditionId",
                table: "CarteJeux",
                column: "ConditionId");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_Prix",
                table: "CarteJeux",
                column: "Prix");

            migrationBuilder.AddForeignKey(
                name: "FK_CarteJeux_Conditions_ConditionId",
                table: "CarteJeux",
                column: "ConditionId",
                principalTable: "Conditions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
