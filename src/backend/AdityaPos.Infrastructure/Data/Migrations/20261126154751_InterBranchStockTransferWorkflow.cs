using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdityaPos.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InterBranchStockTransferWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockTransferItems_ProductVariants_ProductVariantId",
                table: "StockTransferItems");

            migrationBuilder.DropForeignKey(
                name: "FK_StockTransfers_Branches_DestinationBranchId",
                table: "StockTransfers");

            migrationBuilder.DropForeignKey(
                name: "FK_StockTransfers_Branches_SourceBranchId",
                table: "StockTransfers");

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "StockTransfers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ApprovedByUserId",
                table: "StockTransfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "StockTransfers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CancelledByUserId",
                table: "StockTransfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryChallanNumber",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DestinationCompanyId",
                table: "StockTransfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DiscrepancyResolutionNotes",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DiscrepancyStatus",
                table: "StockTransfers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "DriverName",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DriverPhone",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasDiscrepancy",
                table: "StockTransfers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "InterCompanyBlockReason",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterCompanyStatutoryPosted",
                table: "StockTransfers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "RejectedAt",
                table: "StockTransfers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RejectedByUserId",
                table: "StockTransfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RequestedAt",
                table: "StockTransfers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RequestedByUserId",
                table: "StockTransfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolvedAt",
                table: "StockTransfers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ResolvedByUserId",
                table: "StockTransfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceCompanyId",
                table: "StockTransfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TransferType",
                table: "StockTransfers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "TransportMode",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VehicleNumber",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "StockTransfers",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "DiscrepancyNotes",
                table: "StockTransferItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DiscrepancyReason",
                table: "StockTransferItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsDiscrepancyResolved",
                table: "StockTransferItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityDamaged",
                table: "StockTransferItems",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityInTransit",
                table: "StockTransferItems",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityMissing",
                table: "StockTransferItems",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                table: "StockTransferItems",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_StockTransfers_DestinationCompanyId",
                table: "StockTransfers",
                column: "DestinationCompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransfers_SourceCompanyId",
                table: "StockTransfers",
                column: "SourceCompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_StockTransfers_TenantId_DestinationBranchId",
                table: "StockTransfers",
                columns: new[] { "TenantId", "DestinationBranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransfers_TenantId_SourceBranchId",
                table: "StockTransfers",
                columns: new[] { "TenantId", "SourceBranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransfers_TenantId_Status",
                table: "StockTransfers",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StockTransfers_TenantId_TransferType",
                table: "StockTransfers",
                columns: new[] { "TenantId", "TransferType" });

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransferItems_ProductVariants_ProductVariantId",
                table: "StockTransferItems",
                column: "ProductVariantId",
                principalTable: "ProductVariants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransfers_Branches_DestinationBranchId",
                table: "StockTransfers",
                column: "DestinationBranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransfers_Branches_SourceBranchId",
                table: "StockTransfers",
                column: "SourceBranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransfers_Companies_DestinationCompanyId",
                table: "StockTransfers",
                column: "DestinationCompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransfers_Companies_SourceCompanyId",
                table: "StockTransfers",
                column: "SourceCompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockTransferItems_ProductVariants_ProductVariantId",
                table: "StockTransferItems");

            migrationBuilder.DropForeignKey(
                name: "FK_StockTransfers_Branches_DestinationBranchId",
                table: "StockTransfers");

            migrationBuilder.DropForeignKey(
                name: "FK_StockTransfers_Branches_SourceBranchId",
                table: "StockTransfers");

            migrationBuilder.DropForeignKey(
                name: "FK_StockTransfers_Companies_DestinationCompanyId",
                table: "StockTransfers");

            migrationBuilder.DropForeignKey(
                name: "FK_StockTransfers_Companies_SourceCompanyId",
                table: "StockTransfers");

            migrationBuilder.DropIndex(
                name: "IX_StockTransfers_DestinationCompanyId",
                table: "StockTransfers");

            migrationBuilder.DropIndex(
                name: "IX_StockTransfers_SourceCompanyId",
                table: "StockTransfers");

            migrationBuilder.DropIndex(
                name: "IX_StockTransfers_TenantId_DestinationBranchId",
                table: "StockTransfers");

            migrationBuilder.DropIndex(
                name: "IX_StockTransfers_TenantId_SourceBranchId",
                table: "StockTransfers");

            migrationBuilder.DropIndex(
                name: "IX_StockTransfers_TenantId_Status",
                table: "StockTransfers");

            migrationBuilder.DropIndex(
                name: "IX_StockTransfers_TenantId_TransferType",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "CancelledByUserId",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "DeliveryChallanNumber",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "DestinationCompanyId",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "DiscrepancyResolutionNotes",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "DiscrepancyStatus",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "DriverName",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "DriverPhone",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "HasDiscrepancy",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "InterCompanyBlockReason",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "IsInterCompanyStatutoryPosted",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "RejectedAt",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "RejectedByUserId",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "RequestedAt",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "RequestedByUserId",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "ResolvedAt",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "ResolvedByUserId",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "SourceCompanyId",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "TransferType",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "TransportMode",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "VehicleNumber",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "DiscrepancyNotes",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "DiscrepancyReason",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "IsDiscrepancyResolved",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "QuantityDamaged",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "QuantityInTransit",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "QuantityMissing",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "UnitCost",
                table: "StockTransferItems");

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransferItems_ProductVariants_ProductVariantId",
                table: "StockTransferItems",
                column: "ProductVariantId",
                principalTable: "ProductVariants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransfers_Branches_DestinationBranchId",
                table: "StockTransfers",
                column: "DestinationBranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StockTransfers_Branches_SourceBranchId",
                table: "StockTransfers",
                column: "SourceBranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
