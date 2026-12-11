using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdityaPos.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class BranchInventoryAndStockLedgerFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "StockTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "StockTransactions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProductId",
                table: "StockTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityAfter",
                table: "StockTransactions",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityBefore",
                table: "StockTransactions",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceDocumentId",
                table: "StockTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceDocumentNumber",
                table: "StockTransactions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceDocumentType",
                table: "StockTransactions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "BranchStocks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProductId",
                table: "BranchStocks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "BranchStocks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_CompanyId",
                table: "StockTransactions",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_ProductId",
                table: "StockTransactions",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_TenantId_CompanyId_TransactionDate",
                table: "StockTransactions",
                columns: new[] { "TenantId", "CompanyId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_TenantId_ProductId_TransactionDate",
                table: "StockTransactions",
                columns: new[] { "TenantId", "ProductId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_TenantId_SourceDocumentType_SourceDocumen~",
                table: "StockTransactions",
                columns: new[] { "TenantId", "SourceDocumentType", "SourceDocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_BranchStocks_CompanyId",
                table: "BranchStocks",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchStocks_ProductId",
                table: "BranchStocks",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchStocks_TenantId_CompanyId_BranchId",
                table: "BranchStocks",
                columns: new[] { "TenantId", "CompanyId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_BranchStocks_TenantId_ProductId",
                table: "BranchStocks",
                columns: new[] { "TenantId", "ProductId" });

            migrationBuilder.AddForeignKey(
                name: "FK_BranchStocks_Companies_CompanyId",
                table: "BranchStocks",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BranchStocks_Products_ProductId",
                table: "BranchStocks",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransactions_Companies_CompanyId",
                table: "StockTransactions",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransactions_Products_ProductId",
                table: "StockTransactions",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Safe data backfill for existing records
            migrationBuilder.Sql(@"
                UPDATE ""BranchStocks"" bs
                SET ""CompanyId"" = b.""CompanyId""
                FROM ""Branches"" b
                WHERE bs.""BranchId"" = b.""Id"" AND bs.""CompanyId"" IS NULL;

                UPDATE ""BranchStocks"" bs
                SET ""ProductId"" = pv.""ProductId""
                FROM ""ProductVariants"" pv
                WHERE bs.""ProductVariantId"" = pv.""Id"" AND bs.""ProductId"" IS NULL;

                UPDATE ""StockTransactions"" st
                SET ""CompanyId"" = b.""CompanyId""
                FROM ""Branches"" b
                WHERE st.""BranchId"" = b.""Id"" AND st.""CompanyId"" IS NULL;

                UPDATE ""StockTransactions"" st
                SET ""ProductId"" = pv.""ProductId""
                FROM ""ProductVariants"" pv
                WHERE st.""ProductVariantId"" = pv.""Id"" AND st.""ProductId"" IS NULL;

                UPDATE ""StockTransactions""
                SET ""QuantityBefore"" = ""BalanceAfter"" - ""QuantityIn"" + ""QuantityOut"",
                    ""QuantityAfter"" = ""BalanceAfter""
                WHERE ""QuantityBefore"" = 0 AND ""QuantityAfter"" = 0;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BranchStocks_Companies_CompanyId",
                table: "BranchStocks");

            migrationBuilder.DropForeignKey(
                name: "FK_BranchStocks_Products_ProductId",
                table: "BranchStocks");

            migrationBuilder.DropForeignKey(
                name: "FK_StockTransactions_Companies_CompanyId",
                table: "StockTransactions");

            migrationBuilder.DropForeignKey(
                name: "FK_StockTransactions_Products_ProductId",
                table: "StockTransactions");

            migrationBuilder.DropIndex(
                name: "IX_StockTransactions_CompanyId",
                table: "StockTransactions");

            migrationBuilder.DropIndex(
                name: "IX_StockTransactions_ProductId",
                table: "StockTransactions");

            migrationBuilder.DropIndex(
                name: "IX_StockTransactions_TenantId_CompanyId_TransactionDate",
                table: "StockTransactions");

            migrationBuilder.DropIndex(
                name: "IX_StockTransactions_TenantId_ProductId_TransactionDate",
                table: "StockTransactions");

            migrationBuilder.DropIndex(
                name: "IX_StockTransactions_TenantId_SourceDocumentType_SourceDocumen~",
                table: "StockTransactions");

            migrationBuilder.DropIndex(
                name: "IX_BranchStocks_CompanyId",
                table: "BranchStocks");

            migrationBuilder.DropIndex(
                name: "IX_BranchStocks_ProductId",
                table: "BranchStocks");

            migrationBuilder.DropIndex(
                name: "IX_BranchStocks_TenantId_CompanyId_BranchId",
                table: "BranchStocks");

            migrationBuilder.DropIndex(
                name: "IX_BranchStocks_TenantId_ProductId",
                table: "BranchStocks");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "ProductId",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "QuantityAfter",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "QuantityBefore",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "SourceDocumentId",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "SourceDocumentNumber",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "SourceDocumentType",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "BranchStocks");

            migrationBuilder.DropColumn(
                name: "ProductId",
                table: "BranchStocks");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "BranchStocks");
        }
    }
}
