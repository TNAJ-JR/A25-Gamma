using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class UpdateModelsCommandesEtRemboursements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MontantRembourse",
                table: "Commandes");

            migrationBuilder.RenameColumn(
                name: "PaiementIntentId",
                table: "Commandes",
                newName: "ReceiptUrl");

            migrationBuilder.AlterColumn<string>(
                name: "Raison",
                table: "Remboursements",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "InventaireCarteId",
                table: "PanierLignes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "EstTotalementRemboursee",
                table: "Commandes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PaymentIntentId",
                table: "Commandes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "TauxTaxes",
                table: "Commandes",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "ConditionCarte",
                table: "CommandeLignes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "InventaireCarteId",
                table: "CommandeLignes",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InventaireCarteId",
                table: "PanierLignes");

            migrationBuilder.DropColumn(
                name: "EstTotalementRemboursee",
                table: "Commandes");

            migrationBuilder.DropColumn(
                name: "PaymentIntentId",
                table: "Commandes");

            migrationBuilder.DropColumn(
                name: "TauxTaxes",
                table: "Commandes");

            migrationBuilder.DropColumn(
                name: "ConditionCarte",
                table: "CommandeLignes");

            migrationBuilder.DropColumn(
                name: "InventaireCarteId",
                table: "CommandeLignes");

            migrationBuilder.RenameColumn(
                name: "ReceiptUrl",
                table: "Commandes",
                newName: "PaiementIntentId");

            migrationBuilder.AlterColumn<string>(
                name: "Raison",
                table: "Remboursements",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AddColumn<int>(
                name: "MontantRembourse",
                table: "Commandes",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
