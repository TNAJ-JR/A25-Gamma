using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AjoutTablesCarte : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Artistes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NomComplet = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Artistes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Condition",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Description = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Condition", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Langues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Langues", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Series",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Acronyme = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Series", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CarteJeux",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UUID = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Nom = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Rarete = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EstFoil = table.Column<bool>(type: "bit", nullable: false),
                    Couleurs = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CoutsMana = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CoutManaNormalise = table.Column<float>(type: "real", nullable: false),
                    Force = table.Column<int>(type: "int", nullable: true),
                    Resistance = table.Column<int>(type: "int", nullable: true),
                    Loyaute = table.Column<int>(type: "int", nullable: true),
                    IdArtiste = table.Column<int>(type: "int", nullable: false),
                    ArtisteId = table.Column<int>(type: "int", nullable: false),
                    IdLangue = table.Column<int>(type: "int", nullable: false),
                    LangueId = table.Column<int>(type: "int", nullable: false),
                    IdSerie = table.Column<int>(type: "int", nullable: false),
                    SerieId = table.Column<int>(type: "int", nullable: true),
                    multiverseId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    scryfallId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Prix = table.Column<double>(type: "float", nullable: false),
                    IdCondition = table.Column<int>(type: "int", nullable: false),
                    ConditionId = table.Column<int>(type: "int", nullable: true),
                    MaxParClient = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CarteJeux", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CarteJeux_Artistes_ArtisteId",
                        column: x => x.ArtisteId,
                        principalTable: "Artistes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CarteJeux_Condition_ConditionId",
                        column: x => x.ConditionId,
                        principalTable: "Condition",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CarteJeux_Langues_LangueId",
                        column: x => x.LangueId,
                        principalTable: "Langues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CarteJeux_Series_SerieId",
                        column: x => x.SerieId,
                        principalTable: "Series",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SousTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CarteJeuId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SousTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SousTypes_CarteJeux_CarteJeuId",
                        column: x => x.CarteJeuId,
                        principalTable: "CarteJeux",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SuperTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CarteJeuId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SuperTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SuperTypes_CarteJeux_CarteJeuId",
                        column: x => x.CarteJeuId,
                        principalTable: "CarteJeux",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Types",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CarteJeuId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Types", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Types_CarteJeux_CarteJeuId",
                        column: x => x.CarteJeuId,
                        principalTable: "CarteJeux",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Provinces_Name",
                table: "Provinces",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pays_Name",
                table: "Pays",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Artistes_NomComplet",
                table: "Artistes",
                column: "NomComplet",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_ArtisteId",
                table: "CarteJeux",
                column: "ArtisteId");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_ConditionId",
                table: "CarteJeux",
                column: "ConditionId");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_LangueId",
                table: "CarteJeux",
                column: "LangueId");

            migrationBuilder.CreateIndex(
                name: "IX_CarteJeux_SerieId",
                table: "CarteJeux",
                column: "SerieId");

            migrationBuilder.CreateIndex(
                name: "IX_Condition_Description",
                table: "Condition",
                column: "Description",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Langues_Nom",
                table: "Langues",
                column: "Nom",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Series_Acronyme",
                table: "Series",
                column: "Acronyme",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SousTypes_CarteJeuId",
                table: "SousTypes",
                column: "CarteJeuId");

            migrationBuilder.CreateIndex(
                name: "IX_SousTypes_Nom",
                table: "SousTypes",
                column: "Nom",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SuperTypes_CarteJeuId",
                table: "SuperTypes",
                column: "CarteJeuId");

            migrationBuilder.CreateIndex(
                name: "IX_SuperTypes_Nom",
                table: "SuperTypes",
                column: "Nom",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Types_CarteJeuId",
                table: "Types",
                column: "CarteJeuId");

            migrationBuilder.CreateIndex(
                name: "IX_Types_Nom",
                table: "Types",
                column: "Nom",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SousTypes");

            migrationBuilder.DropTable(
                name: "SuperTypes");

            migrationBuilder.DropTable(
                name: "Types");

            migrationBuilder.DropTable(
                name: "CarteJeux");

            migrationBuilder.DropTable(
                name: "Artistes");

            migrationBuilder.DropTable(
                name: "Condition");

            migrationBuilder.DropTable(
                name: "Langues");

            migrationBuilder.DropTable(
                name: "Series");

            migrationBuilder.DropIndex(
                name: "IX_Provinces_Name",
                table: "Provinces");

            migrationBuilder.DropIndex(
                name: "IX_Pays_Name",
                table: "Pays");
        }
    }
}
