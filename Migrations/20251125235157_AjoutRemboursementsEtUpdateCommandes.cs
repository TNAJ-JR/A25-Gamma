using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjoutRemboursementsEtUpdateCommandes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "MontantTotal",
                table: "Commandes",
                type: "int",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AddColumn<int>(
                name: "FraisLivraison",
                table: "Commandes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MontantRembourse",
                table: "Commandes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PaiementIntentId",
                table: "Commandes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "PrixUnitaire",
                table: "CommandeLignes",
                type: "int",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AddColumn<int>(
                name: "PrixUnitaireAvecTaxes",
                table: "CommandeLignes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Remboursements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CommandeId = table.Column<int>(type: "int", nullable: false),
                    EmployeId = table.Column<int>(type: "int", nullable: false),
                    Montant = table.Column<int>(type: "int", nullable: false),
                    Raison = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DateRemboursement = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StripeRefundId = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Remboursements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Remboursements_Commandes_CommandeId",
                        column: x => x.CommandeId,
                        principalTable: "Commandes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Remboursements_Employes_EmployeId",
                        column: x => x.EmployeId,
                        principalTable: "Employes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RemboursementLignes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RemboursementId = table.Column<int>(type: "int", nullable: false),
                    CommandeLigneId = table.Column<int>(type: "int", nullable: false),
                    QuantiteRemboursee = table.Column<int>(type: "int", nullable: false),
                    MontantRembourse = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RemboursementLignes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RemboursementLignes_CommandeLignes_CommandeLigneId",
                        column: x => x.CommandeLigneId,
                        principalTable: "CommandeLignes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RemboursementLignes_Remboursements_RemboursementId",
                        column: x => x.RemboursementId,
                        principalTable: "Remboursements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RemboursementLignes_CommandeLigneId",
                table: "RemboursementLignes",
                column: "CommandeLigneId");

            migrationBuilder.CreateIndex(
                name: "IX_RemboursementLignes_RemboursementId",
                table: "RemboursementLignes",
                column: "RemboursementId");

            migrationBuilder.CreateIndex(
                name: "IX_Remboursements_CommandeId",
                table: "Remboursements",
                column: "CommandeId");

            migrationBuilder.CreateIndex(
                name: "IX_Remboursements_EmployeId",
                table: "Remboursements",
                column: "EmployeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RemboursementLignes");

            migrationBuilder.DropTable(
                name: "Remboursements");

            migrationBuilder.DropColumn(
                name: "FraisLivraison",
                table: "Commandes");

            migrationBuilder.DropColumn(
                name: "MontantRembourse",
                table: "Commandes");

            migrationBuilder.DropColumn(
                name: "PaiementIntentId",
                table: "Commandes");

            migrationBuilder.DropColumn(
                name: "PrixUnitaireAvecTaxes",
                table: "CommandeLignes");

            migrationBuilder.AlterColumn<double>(
                name: "MontantTotal",
                table: "Commandes",
                type: "float",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<double>(
                name: "PrixUnitaire",
                table: "CommandeLignes",
                type: "float",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");
        }
    }
}
