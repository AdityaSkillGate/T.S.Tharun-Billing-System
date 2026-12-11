using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdityaPos.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase15SalesReturnAndExchange : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "SalesReturns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CustomerId",
                table: "SalesReturns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerName",
                table: "SalesReturns",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CustomerPhone",
                table: "SalesReturns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeAmount",
                table: "SalesReturns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ExchangeInvoiceNumber",
                table: "SalesReturns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ExchangeSaleId",
                table: "SalesReturns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "NetSettlementAmount",
                table: "SalesReturns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "OriginalInvoiceNumber",
                table: "SalesReturns",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PaymentDetails",
                table: "SalesReturns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentReference",
                table: "SalesReturns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ReturnItemsCgst",
                table: "SalesReturns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReturnItemsIgst",
                table: "SalesReturns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReturnItemsSgst",
                table: "SalesReturns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReturnItemsTaxable",
                table: "SalesReturns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReturnItemsTotalTax",
                table: "SalesReturns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "SettlementDirection",
                table: "SalesReturns",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SettlementType",
                table: "SalesReturns",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "SalesReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "SalesReturnItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "SalesReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "SalesReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRatePercentage",
                table: "SalesReturnItems",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableAmount",
                table: "SalesReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalTaxAmount",
                table: "SalesReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "UnitName",
                table: "SalesReturnItems",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "VariantName",
                table: "SalesReturnItems",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_CompanyId",
                table: "SalesReturns",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_CustomerId",
                table: "SalesReturns",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_ExchangeSaleId",
                table: "SalesReturns",
                column: "ExchangeSaleId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_TenantId_BranchId_ReturnDate",
                table: "SalesReturns",
                columns: new[] { "TenantId", "BranchId", "ReturnDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_TenantId_CompanyId_ReturnDate",
                table: "SalesReturns",
                columns: new[] { "TenantId", "CompanyId", "ReturnDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_TenantId_CustomerPhone",
                table: "SalesReturns",
                columns: new[] { "TenantId", "CustomerPhone" });

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_TenantId_OriginalSaleId",
                table: "SalesReturns",
                columns: new[] { "TenantId", "OriginalSaleId" });

            migrationBuilder.AddForeignKey(
                name: "FK_SalesReturns_Companies_CompanyId",
                table: "SalesReturns",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesReturns_Customers_CustomerId",
                table: "SalesReturns",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesReturns_Sales_ExchangeSaleId",
                table: "SalesReturns",
                column: "ExchangeSaleId",
                principalTable: "Sales",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturns_Companies_CompanyId",
                table: "SalesReturns");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturns_Customers_CustomerId",
                table: "SalesReturns");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesReturns_Sales_ExchangeSaleId",
                table: "SalesReturns");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturns_CompanyId",
                table: "SalesReturns");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturns_CustomerId",
                table: "SalesReturns");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturns_ExchangeSaleId",
                table: "SalesReturns");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturns_TenantId_BranchId_ReturnDate",
                table: "SalesReturns");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturns_TenantId_CompanyId_ReturnDate",
                table: "SalesReturns");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturns_TenantId_CustomerPhone",
                table: "SalesReturns");

            migrationBuilder.DropIndex(
                name: "IX_SalesReturns_TenantId_OriginalSaleId",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "CustomerName",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "CustomerPhone",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "ExchangeAmount",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "ExchangeInvoiceNumber",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "ExchangeSaleId",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "NetSettlementAmount",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "OriginalInvoiceNumber",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "PaymentDetails",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "PaymentReference",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "ReturnItemsCgst",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "ReturnItemsIgst",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "ReturnItemsSgst",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "ReturnItemsTaxable",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "ReturnItemsTotalTax",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "SettlementDirection",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "SettlementType",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "TaxRatePercentage",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "TaxableAmount",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "TotalTaxAmount",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "UnitName",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "VariantName",
                table: "SalesReturnItems");
        }
    }
}
