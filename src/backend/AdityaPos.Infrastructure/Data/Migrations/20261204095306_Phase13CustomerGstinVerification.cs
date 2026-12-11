using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdityaPos.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase13CustomerGstinVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CustomerBillingAddress",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerDeliveryAddress",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerLegalName",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerTradeName",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerVerificationStatusSnapshot",
                table: "Sales",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancellationDate",
                table: "Customers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Customers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPerson",
                table: "Customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CustomerType",
                table: "Customers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryAddress",
                table: "Customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "District",
                table: "Customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GSTINStatus",
                table: "Customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastVerificationResult",
                table: "Customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastVerificationSource",
                table: "Customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastVerifiedAt",
                table: "Customers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LegalName",
                table: "Customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegisteredAddress",
                table: "Customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RegistrationDate",
                table: "Customers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxpayerType",
                table: "Customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TradeName",
                table: "Customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VerificationStatus",
                table: "Customers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "CustomerGstinVerificationHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    PerformedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PerformedByUserName = table.Column<string>(type: "text", nullable: true),
                    GstinQueried = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    VerificationStatus = table.Column<int>(type: "integer", nullable: false),
                    ResultStatusLabel = table.Column<string>(type: "text", nullable: false),
                    ReturnedLegalName = table.Column<string>(type: "text", nullable: true),
                    ReturnedTradeName = table.Column<string>(type: "text", nullable: true),
                    ReturnedAddress = table.Column<string>(type: "text", nullable: true),
                    ReturnedState = table.Column<string>(type: "text", nullable: true),
                    ReturnedStateCode = table.Column<string>(type: "text", nullable: true),
                    ReturnedDistrict = table.Column<string>(type: "text", nullable: true),
                    ReturnedCity = table.Column<string>(type: "text", nullable: true),
                    ReturnedPincode = table.Column<string>(type: "text", nullable: true),
                    ReturnedTaxpayerType = table.Column<string>(type: "text", nullable: true),
                    ReturnedRegistrationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReturnedCancellationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ApiResponseStatusCode = table.Column<int>(type: "integer", nullable: false),
                    CreditsRemaining = table.Column<int>(type: "integer", nullable: true),
                    ResponseTimeMs = table.Column<int>(type: "integer", nullable: true),
                    ErrorCode = table.Column<string>(type: "text", nullable: true),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                    Source = table.Column<string>(type: "text", nullable: false),
                    WasFromCache = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerGstinVerificationHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerGstinVerificationHistories_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerGstinVerificationHistories_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerGstinVerificationHistories_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "GstinIntegrationStatuses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastKnownCreditsRemaining = table.Column<int>(type: "integer", nullable: true),
                    LastCreditsReportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastSuccessfulLookupAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastAttemptedLookupAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TotalSuccessfulLookups = table.Column<int>(type: "integer", nullable: false),
                    TotalFailedLookups = table.Column<int>(type: "integer", nullable: false),
                    LastErrorCode = table.Column<string>(type: "text", nullable: true),
                    LastErrorMessage = table.Column<string>(type: "text", nullable: true),
                    IsOutOfCredits = table.Column<bool>(type: "boolean", nullable: false),
                    LowCreditThreshold = table.Column<int>(type: "integer", nullable: false),
                    CriticalCreditThreshold = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GstinIntegrationStatuses", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_CompanyId",
                table: "Customers",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_TenantId_CompanyId_GSTIN",
                table: "Customers",
                columns: new[] { "TenantId", "CompanyId", "GSTIN" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerGstinVerificationHistories_BranchId",
                table: "CustomerGstinVerificationHistories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerGstinVerificationHistories_CompanyId",
                table: "CustomerGstinVerificationHistories",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerGstinVerificationHistories_CustomerId",
                table: "CustomerGstinVerificationHistories",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerGstinVerificationHistories_TenantId_CompanyId_Custo~",
                table: "CustomerGstinVerificationHistories",
                columns: new[] { "TenantId", "CompanyId", "CustomerId", "VerifiedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerGstinVerificationHistories_TenantId_CompanyId_Gstin~",
                table: "CustomerGstinVerificationHistories",
                columns: new[] { "TenantId", "CompanyId", "GstinQueried" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerGstinVerificationHistories_TenantId_VerifiedAt",
                table: "CustomerGstinVerificationHistories",
                columns: new[] { "TenantId", "VerifiedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_GstinIntegrationStatuses_TenantId",
                table: "GstinIntegrationStatuses",
                column: "TenantId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Customers_Companies_CompanyId",
                table: "Customers",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Customers_Companies_CompanyId",
                table: "Customers");

            migrationBuilder.DropTable(
                name: "CustomerGstinVerificationHistories");

            migrationBuilder.DropTable(
                name: "GstinIntegrationStatuses");

            migrationBuilder.DropIndex(
                name: "IX_Customers_CompanyId",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_Customers_TenantId_CompanyId_GSTIN",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "CustomerBillingAddress",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "CustomerDeliveryAddress",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "CustomerLegalName",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "CustomerTradeName",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "CustomerVerificationStatusSnapshot",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "CancellationDate",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ContactPerson",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "CustomerType",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "DeliveryAddress",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "District",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "GSTINStatus",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "LastVerificationResult",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "LastVerificationSource",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "LastVerifiedAt",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "LegalName",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "RegisteredAddress",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "RegistrationDate",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "TaxpayerType",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "TradeName",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "VerificationStatus",
                table: "Customers");
        }
    }
}
