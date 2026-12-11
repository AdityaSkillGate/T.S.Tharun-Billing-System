using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdityaPos.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class MultiCompanyAndFiveBranchArchitecture : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Branches_Companies_CompanyId",
                table: "Branches");

            migrationBuilder.DropForeignKey(
                name: "FK_Sales_Branches_BranchId",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceSequences_TenantId_BranchId_DocumentType_FinancialYe~",
                table: "InvoiceSequences");

            migrationBuilder.DropIndex(
                name: "IX_Companies_TenantId",
                table: "Companies");

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Sales",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerAddress",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerCity",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerEmail",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerGstin",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerLegalName",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerPhone",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerState",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerStateCode",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerTradeName",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "InvoiceSequences",
                type: "uuid",
                nullable: true);

            // Safe Backfill: Populate CompanyId for existing Sales and InvoiceSequences from Branch mapping
            migrationBuilder.Sql(@"
                UPDATE ""Sales"" s
                SET ""CompanyId"" = b.""CompanyId""
                FROM ""Branches"" b
                WHERE s.""BranchId"" = b.""Id"" AND s.""CompanyId"" IS NULL;
            ");

            migrationBuilder.Sql(@"
                UPDATE ""Sales"" s
                SET ""SellerLegalName"" = c.""LegalName"",
                    ""SellerTradeName"" = c.""TradeName"",
                    ""SellerGstin"" = c.""GSTIN"",
                    ""SellerAddress"" = COALESCE(b.""AddressLine1"", c.""AddressLine1""),
                    ""SellerCity"" = COALESCE(b.""City"", c.""City""),
                    ""SellerState"" = COALESCE(b.""State"", c.""State""),
                    ""SellerStateCode"" = COALESCE(b.""StateCode"", c.""StateCode""),
                    ""SellerPhone"" = COALESCE(b.""Phone"", c.""Phone""),
                    ""SellerEmail"" = COALESCE(b.""Email"", c.""Email"")
                FROM ""Companies"" c, ""Branches"" b
                WHERE s.""CompanyId"" = c.""Id"" AND s.""BranchId"" = b.""Id"" AND s.""SellerLegalName"" IS NULL;
            ");

            migrationBuilder.Sql(@"
                UPDATE ""InvoiceSequences"" seq
                SET ""CompanyId"" = b.""CompanyId""
                FROM ""Branches"" b
                WHERE seq.""BranchId"" = b.""Id"" AND seq.""CompanyId"" IS NULL;
            ");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_CompanyId",
                table: "Sales",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_TenantId_CompanyId_InvoiceDate_Status",
                table: "Sales",
                columns: new[] { "TenantId", "CompanyId", "InvoiceDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceSequences_BranchId",
                table: "InvoiceSequences",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceSequences_CompanyId",
                table: "InvoiceSequences",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceSequences_TenantId_CompanyId_BranchId_DocumentType_F~",
                table: "InvoiceSequences",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "DocumentType", "FinancialYear" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Companies_TenantId_GSTIN",
                table: "Companies",
                columns: new[] { "TenantId", "GSTIN" });

            migrationBuilder.AddForeignKey(
                name: "FK_Branches_Companies_CompanyId",
                table: "Branches",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceSequences_Branches_BranchId",
                table: "InvoiceSequences",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceSequences_Companies_CompanyId",
                table: "InvoiceSequences",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_Branches_BranchId",
                table: "Sales",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_Companies_CompanyId",
                table: "Sales",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Branches_Companies_CompanyId",
                table: "Branches");

            migrationBuilder.DropForeignKey(
                name: "FK_InvoiceSequences_Branches_BranchId",
                table: "InvoiceSequences");

            migrationBuilder.DropForeignKey(
                name: "FK_InvoiceSequences_Companies_CompanyId",
                table: "InvoiceSequences");

            migrationBuilder.DropForeignKey(
                name: "FK_Sales_Branches_BranchId",
                table: "Sales");

            migrationBuilder.DropForeignKey(
                name: "FK_Sales_Companies_CompanyId",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Sales_CompanyId",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Sales_TenantId_CompanyId_InvoiceDate_Status",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceSequences_BranchId",
                table: "InvoiceSequences");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceSequences_CompanyId",
                table: "InvoiceSequences");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceSequences_TenantId_CompanyId_BranchId_DocumentType_F~",
                table: "InvoiceSequences");

            migrationBuilder.DropIndex(
                name: "IX_Companies_TenantId_GSTIN",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SellerAddress",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SellerCity",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SellerEmail",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SellerGstin",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SellerLegalName",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SellerPhone",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SellerState",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SellerStateCode",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "SellerTradeName",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "InvoiceSequences");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceSequences_TenantId_BranchId_DocumentType_FinancialYe~",
                table: "InvoiceSequences",
                columns: new[] { "TenantId", "BranchId", "DocumentType", "FinancialYear" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Companies_TenantId",
                table: "Companies",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_Branches_Companies_CompanyId",
                table: "Branches",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_Branches_BranchId",
                table: "Sales",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
