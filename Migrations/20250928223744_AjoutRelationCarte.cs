using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjoutRelationCarte : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SousTypes_CarteJeux_CarteJeuId",
                table: "SousTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_SuperTypes_CarteJeux_CarteJeuId",
                table: "SuperTypes");

            migrationBuilder.DropForeignKey(
                name: "FK_Types_CarteJeux_CarteJeuId",
                table: "Types");

            migrationBuilder.DropIndex(
                name: "IX_Types_CarteJeuId",
                table: "Types");

            migrationBuilder.DropIndex(
                name: "IX_SuperTypes_CarteJeuId",
                table: "SuperTypes");

            migrationBuilder.DropIndex(
                name: "IX_SousTypes_CarteJeuId",
                table: "SousTypes");

            migrationBuilder.DropColumn(
                name: "CarteJeuId",
                table: "Types");

            migrationBuilder.DropColumn(
                name: "CarteJeuId",
                table: "SuperTypes");

            migrationBuilder.DropColumn(
                name: "CarteJeuId",
                table: "SousTypes");

            migrationBuilder.CreateTable(
                name: "CarteJeuSousType",
                columns: table => new
                {
                    CartesId = table.Column<int>(type: "int", nullable: false),
                    SousTypesId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CarteJeuSousType", x => new { x.CartesId, x.SousTypesId });
                    table.ForeignKey(
                        name: "FK_CarteJeuSousType_CarteJeux_CartesId",
                        column: x => x.CartesId,
                        principalTable: "CarteJeux",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CarteJeuSousType_SousTypes_SousTypesId",
                        column: x => x.SousTypesId,
                        principalTable: "SousTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CarteJeuSuperType",
                columns: table => new
                {
                    CartesId = table.Column<int>(type: "int", nullable: false),
                    SuperTypesId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CarteJeuSuperType", x => new { x.CartesId, x.SuperTypesId });
                    table.ForeignKey(
                        name: "FK_CarteJeuSuperType_CarteJeux_CartesId",
                        column: x => x.CartesId,
                        principalTable: "CarteJeux",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CarteJeuSuperType_SuperTypes_SuperTypesId",
                        column: x => x.SuperTypesId,
                        principalTable: "SuperTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CarteJeuType",
                columns: table => new
                {
                    CartesId = table.Column<int>(type: "int", nullable: false),
                    TypesId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CarteJeuType", x => new { x.CartesId, x.TypesId });
                    table.ForeignKey(
                        name: "FK_CarteJeuType_CarteJeux_CartesId",
                        column: x => x.CartesId,
                        principalTable: "CarteJeux",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CarteJeuType_Types_TypesId",
                        column: x => x.TypesId,
                        principalTable: "Types",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeuSousType_SousTypesId",
                table: "CarteJeuSousType",
                column: "SousTypesId");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeuSuperType_SuperTypesId",
                table: "CarteJeuSuperType",
                column: "SuperTypesId");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeuType_TypesId",
                table: "CarteJeuType",
                column: "TypesId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CarteJeuSousType");

            migrationBuilder.DropTable(
                name: "CarteJeuSuperType");

            migrationBuilder.DropTable(
                name: "CarteJeuType");

            migrationBuilder.AddColumn<int>(
                name: "CarteJeuId",
                table: "Types",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CarteJeuId",
                table: "SuperTypes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CarteJeuId",
                table: "SousTypes",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Types_CarteJeuId",
                table: "Types",
                column: "CarteJeuId");

            migrationBuilder.CreateIndex(
                name: "IX_SuperTypes_CarteJeuId",
                table: "SuperTypes",
                column: "CarteJeuId");

            migrationBuilder.CreateIndex(
                name: "IX_SousTypes_CarteJeuId",
                table: "SousTypes",
                column: "CarteJeuId");

            migrationBuilder.AddForeignKey(
                name: "FK_SousTypes_CarteJeux_CarteJeuId",
                table: "SousTypes",
                column: "CarteJeuId",
                principalTable: "CarteJeux",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SuperTypes_CarteJeux_CarteJeuId",
                table: "SuperTypes",
                column: "CarteJeuId",
                principalTable: "CarteJeux",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Types_CarteJeux_CarteJeuId",
                table: "Types",
                column: "CarteJeuId",
                principalTable: "CarteJeux",
                principalColumn: "Id");
        }
    }
}
