using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdityaPos.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase16StockAdjustmentSellingPriceAndGstMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "EffectiveSellingPrice",
                table: "StockAdjustmentItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSellingPriceGstInclusive",
                table: "StockAdjustmentItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "SellingPrice",
                table: "StockAdjustmentItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EffectiveSellingPrice",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "IsSellingPriceGstInclusive",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "SellingPrice",
                table: "StockAdjustmentItems");
        }
    }
}
