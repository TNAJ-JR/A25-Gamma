using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Projet.Migrations
{
    /// <inheritdoc />
    public partial class AlterPromotionFoilEtNonFoil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ForeignDataPromotion_ForeignData_foreignDatasId",
                table: "ForeignDataPromotion");

            migrationBuilder.DropForeignKey(
                name: "FK_ForeignDataPromotion_Promotions_PromotionsId",
                table: "ForeignDataPromotion");

            migrationBuilder.RenameColumn(
                name: "foreignDatasId",
                table: "ForeignDataPromotion",
                newName: "ForeignDataId");

            migrationBuilder.RenameColumn(
                name: "PromotionsId",
                table: "ForeignDataPromotion",
                newName: "PromotionId");

            migrationBuilder.RenameIndex(
                name: "IX_ForeignDataPromotion_foreignDatasId",
                table: "ForeignDataPromotion",
                newName: "IX_ForeignDataPromotion_ForeignDataId");

            migrationBuilder.AddColumn<bool>(
                name: "InclutFoil",
                table: "ForeignDataPromotion",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "InclutNonFoil",
                table: "ForeignDataPromotion",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddForeignKey(
                name: "FK_ForeignDataPromotion_ForeignData_ForeignDataId",
                table: "ForeignDataPromotion",
                column: "ForeignDataId",
                principalTable: "ForeignData",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ForeignDataPromotion_Promotions_PromotionId",
                table: "ForeignDataPromotion",
                column: "PromotionId",
                principalTable: "Promotions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ForeignDataPromotion_ForeignData_ForeignDataId",
                table: "ForeignDataPromotion");

            migrationBuilder.DropForeignKey(
                name: "FK_ForeignDataPromotion_Promotions_PromotionId",
                table: "ForeignDataPromotion");

            migrationBuilder.DropColumn(
                name: "InclutFoil",
                table: "ForeignDataPromotion");

            migrationBuilder.DropColumn(
                name: "InclutNonFoil",
                table: "ForeignDataPromotion");

            migrationBuilder.RenameColumn(
                name: "ForeignDataId",
                table: "ForeignDataPromotion",
                newName: "foreignDatasId");

            migrationBuilder.RenameColumn(
                name: "PromotionId",
                table: "ForeignDataPromotion",
                newName: "PromotionsId");

            migrationBuilder.RenameIndex(
                name: "IX_ForeignDataPromotion_ForeignDataId",
                table: "ForeignDataPromotion",
                newName: "IX_ForeignDataPromotion_foreignDatasId");

            migrationBuilder.AddForeignKey(
                name: "FK_ForeignDataPromotion_ForeignData_foreignDatasId",
                table: "ForeignDataPromotion",
                column: "foreignDatasId",
                principalTable: "ForeignData",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ForeignDataPromotion_Promotions_PromotionsId",
                table: "ForeignDataPromotion",
                column: "PromotionsId",
                principalTable: "Promotions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
