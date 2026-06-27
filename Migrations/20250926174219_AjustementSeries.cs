using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjustementSeries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CarteJeux_Condition_ConditionId",
                table: "CarteJeux");

            migrationBuilder.DropForeignKey(
                name: "FK_CarteJeux_Series_SerieId",
                table: "CarteJeux");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Condition",
                table: "Condition");

            migrationBuilder.DropColumn(
                name: "IdArtiste",
                table: "CarteJeux");

            migrationBuilder.DropColumn(
                name: "IdCondition",
                table: "CarteJeux");

            migrationBuilder.DropColumn(
                name: "IdLangue",
                table: "CarteJeux");

            migrationBuilder.DropColumn(
                name: "IdSerie",
                table: "CarteJeux");

            migrationBuilder.RenameTable(
                name: "Condition",
                newName: "Conditions");

            migrationBuilder.RenameColumn(
                name: "NomComplet",
                table: "Artistes",
                newName: "Nom");

            migrationBuilder.RenameIndex(
                name: "IX_Artistes_NomComplet",
                table: "Artistes",
                newName: "IX_Artistes_Nom");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "Conditions",
                newName: "Nom");

            migrationBuilder.RenameIndex(
                name: "IX_Condition_Description",
                table: "Conditions",
                newName: "IX_Conditions_Nom");

            migrationBuilder.AlterColumn<string>(
                name: "Nom",
                table: "Series",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<int>(
                name: "SerieId",
                table: "CarteJeux",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ConditionId",
                table: "CarteJeux",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Conditions",
                table: "Conditions",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "Raretes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Raretes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Series_Nom",
                table: "Series",
                column: "Nom",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Raretes_Nom",
                table: "Raretes",
                column: "Nom",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CarteJeux_Conditions_ConditionId",
                table: "CarteJeux",
                column: "ConditionId",
                principalTable: "Conditions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CarteJeux_Series_SerieId",
                table: "CarteJeux",
                column: "SerieId",
                principalTable: "Series",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CarteJeux_Conditions_ConditionId",
                table: "CarteJeux");

            migrationBuilder.DropForeignKey(
                name: "FK_CarteJeux_Series_SerieId",
                table: "CarteJeux");

            migrationBuilder.DropTable(
                name: "Raretes");

            migrationBuilder.DropIndex(
                name: "IX_Series_Nom",
                table: "Series");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Conditions",
                table: "Conditions");

            migrationBuilder.RenameTable(
                name: "Conditions",
                newName: "Condition");

            migrationBuilder.RenameColumn(
                name: "Nom",
                table: "Artistes",
                newName: "NomComplet");

            migrationBuilder.RenameIndex(
                name: "IX_Artistes_Nom",
                table: "Artistes",
                newName: "IX_Artistes_NomComplet");

            migrationBuilder.RenameColumn(
                name: "Nom",
                table: "Condition",
                newName: "Description");

            migrationBuilder.RenameIndex(
                name: "IX_Conditions_Nom",
                table: "Condition",
                newName: "IX_Condition_Description");

            migrationBuilder.AlterColumn<string>(
                name: "Nom",
                table: "Series",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<int>(
                name: "SerieId",
                table: "CarteJeux",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "ConditionId",
                table: "CarteJeux",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "IdArtiste",
                table: "CarteJeux",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IdCondition",
                table: "CarteJeux",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IdLangue",
                table: "CarteJeux",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IdSerie",
                table: "CarteJeux",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Condition",
                table: "Condition",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CarteJeux_Condition_ConditionId",
                table: "CarteJeux",
                column: "ConditionId",
                principalTable: "Condition",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CarteJeux_Series_SerieId",
                table: "CarteJeux",
                column: "SerieId",
                principalTable: "Series",
                principalColumn: "Id");
        }
    }
}
