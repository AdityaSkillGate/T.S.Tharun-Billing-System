using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdityaPos.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SupplierAccountsPayableWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SupplierPayments_Branches_BranchId",
                table: "SupplierPayments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupplierPayments_Suppliers_SupplierId",
                table: "SupplierPayments");

            migrationBuilder.AddColumn<Guid>(
                name: "SupplierInvoiceId",
                table: "SupplierReturns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                table: "SupplierPayments",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AddColumn<decimal>(
                name: "AllocatedAmount",
                table: "SupplierPayments",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "SupplierPayments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "SupplierPayments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReversalReason",
                table: "SupplierPayments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReversedAt",
                table: "SupplierPayments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReversedByUserId",
                table: "SupplierPayments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "SupplierPayments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "UnallocatedAmount",
                table: "SupplierPayments",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "SupplierInvoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchaseReceiptId = table.Column<Guid>(type: "uuid", nullable: true),
                    SupplierInvoiceNumber = table.Column<string>(type: "text", nullable: false),
                    InternalInvoiceNumber = table.Column<string>(type: "text", nullable: false),
                    InvoiceDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SubTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxableAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    OtherCharges = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    GrandTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PaidAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    BalanceDue = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierInvoices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplierInvoices_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierInvoices_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierInvoices_PurchaseReceipts_PurchaseReceiptId",
                        column: x => x.PurchaseReceiptId,
                        principalTable: "PurchaseReceipts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_SupplierInvoices_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierInvoices_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupplierPayableLedgers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierInvoiceId = table.Column<Guid>(type: "uuid", nullable: true),
                    SupplierPaymentId = table.Column<Guid>(type: "uuid", nullable: true),
                    SupplierReturnId = table.Column<Guid>(type: "uuid", nullable: true),
                    EntryType = table.Column<int>(type: "integer", nullable: false),
                    EntryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "text", nullable: false),
                    DebitAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreditAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    RunningBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierPayableLedgers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplierPayableLedgers_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierPayableLedgers_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierPayableLedgers_SupplierInvoices_SupplierInvoiceId",
                        column: x => x.SupplierInvoiceId,
                        principalTable: "SupplierInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierPayableLedgers_SupplierPayments_SupplierPaymentId",
                        column: x => x.SupplierPaymentId,
                        principalTable: "SupplierPayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierPayableLedgers_SupplierReturns_SupplierReturnId",
                        column: x => x.SupplierReturnId,
                        principalTable: "SupplierReturns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierPayableLedgers_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierPayableLedgers_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupplierPaymentAllocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierPaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierInvoiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    AllocatedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    AllocationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsReversed = table.Column<bool>(type: "boolean", nullable: false),
                    ReversedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierPaymentAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplierPaymentAllocations_SupplierInvoices_SupplierInvoice~",
                        column: x => x.SupplierInvoiceId,
                        principalTable: "SupplierInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplierPaymentAllocations_SupplierPayments_SupplierPayment~",
                        column: x => x.SupplierPaymentId,
                        principalTable: "SupplierPayments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupplierPaymentAllocations_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierReturns_SupplierInvoiceId",
                table: "SupplierReturns",
                column: "SupplierInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayments_CompanyId",
                table: "SupplierPayments",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayments_TenantId_BranchId_PaymentDate",
                table: "SupplierPayments",
                columns: new[] { "TenantId", "BranchId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayments_TenantId_CompanyId_PaymentDate",
                table: "SupplierPayments",
                columns: new[] { "TenantId", "CompanyId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayments_TenantId_Status",
                table: "SupplierPayments",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayments_TenantId_SupplierId_PaymentDate",
                table: "SupplierPayments",
                columns: new[] { "TenantId", "SupplierId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_BranchId",
                table: "SupplierInvoices",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_CompanyId",
                table: "SupplierInvoices",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_PurchaseReceiptId",
                table: "SupplierInvoices",
                column: "PurchaseReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_SupplierId",
                table: "SupplierInvoices",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_TenantId_BranchId_InvoiceDate",
                table: "SupplierInvoices",
                columns: new[] { "TenantId", "BranchId", "InvoiceDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_TenantId_CompanyId_InvoiceDate",
                table: "SupplierInvoices",
                columns: new[] { "TenantId", "CompanyId", "InvoiceDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_TenantId_CompanyId_SupplierId_SupplierInvo~",
                table: "SupplierInvoices",
                columns: new[] { "TenantId", "CompanyId", "SupplierId", "SupplierInvoiceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_TenantId_InternalInvoiceNumber",
                table: "SupplierInvoices",
                columns: new[] { "TenantId", "InternalInvoiceNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_TenantId_Status",
                table: "SupplierInvoices",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_BranchId",
                table: "SupplierPayableLedgers",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_CompanyId",
                table: "SupplierPayableLedgers",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_SupplierId",
                table: "SupplierPayableLedgers",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_SupplierInvoiceId",
                table: "SupplierPayableLedgers",
                column: "SupplierInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_SupplierPaymentId",
                table: "SupplierPayableLedgers",
                column: "SupplierPaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_SupplierReturnId",
                table: "SupplierPayableLedgers",
                column: "SupplierReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_TenantId_BranchId_EntryDate",
                table: "SupplierPayableLedgers",
                columns: new[] { "TenantId", "BranchId", "EntryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_TenantId_CompanyId_EntryDate",
                table: "SupplierPayableLedgers",
                columns: new[] { "TenantId", "CompanyId", "EntryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_TenantId_SupplierId_EntryDate",
                table: "SupplierPayableLedgers",
                columns: new[] { "TenantId", "SupplierId", "EntryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_TenantId_SupplierInvoiceId",
                table: "SupplierPayableLedgers",
                columns: new[] { "TenantId", "SupplierInvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_TenantId_SupplierPaymentId",
                table: "SupplierPayableLedgers",
                columns: new[] { "TenantId", "SupplierPaymentId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayableLedgers_TenantId_SupplierReturnId",
                table: "SupplierPayableLedgers",
                columns: new[] { "TenantId", "SupplierReturnId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPaymentAllocations_SupplierInvoiceId",
                table: "SupplierPaymentAllocations",
                column: "SupplierInvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPaymentAllocations_SupplierPaymentId",
                table: "SupplierPaymentAllocations",
                column: "SupplierPaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPaymentAllocations_TenantId_SupplierInvoiceId",
                table: "SupplierPaymentAllocations",
                columns: new[] { "TenantId", "SupplierInvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPaymentAllocations_TenantId_SupplierPaymentId",
                table: "SupplierPaymentAllocations",
                columns: new[] { "TenantId", "SupplierPaymentId" });

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierPayments_Branches_BranchId",
                table: "SupplierPayments",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierPayments_Companies_CompanyId",
                table: "SupplierPayments",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierPayments_Suppliers_SupplierId",
                table: "SupplierPayments",
                column: "SupplierId",
                principalTable: "Suppliers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierPayments_Tenants_TenantId",
                table: "SupplierPayments",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierReturns_SupplierInvoices_SupplierInvoiceId",
                table: "SupplierReturns",
                column: "SupplierInvoiceId",
                principalTable: "SupplierInvoices",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SupplierPayments_Branches_BranchId",
                table: "SupplierPayments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupplierPayments_Companies_CompanyId",
                table: "SupplierPayments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupplierPayments_Suppliers_SupplierId",
                table: "SupplierPayments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupplierPayments_Tenants_TenantId",
                table: "SupplierPayments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupplierReturns_SupplierInvoices_SupplierInvoiceId",
                table: "SupplierReturns");

            migrationBuilder.DropTable(
                name: "SupplierPayableLedgers");

            migrationBuilder.DropTable(
                name: "SupplierPaymentAllocations");

            migrationBuilder.DropTable(
                name: "SupplierInvoices");

            migrationBuilder.DropIndex(
                name: "IX_SupplierReturns_SupplierInvoiceId",
                table: "SupplierReturns");

            migrationBuilder.DropIndex(
                name: "IX_SupplierPayments_CompanyId",
                table: "SupplierPayments");

            migrationBuilder.DropIndex(
                name: "IX_SupplierPayments_TenantId_BranchId_PaymentDate",
                table: "SupplierPayments");

            migrationBuilder.DropIndex(
                name: "IX_SupplierPayments_TenantId_CompanyId_PaymentDate",
                table: "SupplierPayments");

            migrationBuilder.DropIndex(
                name: "IX_SupplierPayments_TenantId_Status",
                table: "SupplierPayments");

            migrationBuilder.DropIndex(
                name: "IX_SupplierPayments_TenantId_SupplierId_PaymentDate",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "SupplierInvoiceId",
                table: "SupplierReturns");

            migrationBuilder.DropColumn(
                name: "AllocatedAmount",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "ReversalReason",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "ReversedAt",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "ReversedByUserId",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "UnallocatedAmount",
                table: "SupplierPayments");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                table: "SupplierPayments",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierPayments_Branches_BranchId",
                table: "SupplierPayments",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierPayments_Suppliers_SupplierId",
                table: "SupplierPayments",
                column: "SupplierId",
                principalTable: "Suppliers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
