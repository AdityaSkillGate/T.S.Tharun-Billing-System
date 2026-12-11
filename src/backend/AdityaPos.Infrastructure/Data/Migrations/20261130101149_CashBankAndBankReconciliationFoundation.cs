using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdityaPos.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CashBankAndBankReconciliationFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CashBankAccounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccountCode = table.Column<string>(type: "text", nullable: false),
                    AccountName = table.Column<string>(type: "text", nullable: false),
                    AccountType = table.Column<int>(type: "integer", nullable: false),
                    BankName = table.Column<string>(type: "text", nullable: true),
                    AccountNumberMasked = table.Column<string>(type: "text", nullable: true),
                    IFSC = table.Column<string>(type: "text", nullable: true),
                    BranchName = table.Column<string>(type: "text", nullable: true),
                    LinkedGeneralLedgerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    OpeningBalanceDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CurrentBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashBankAccounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CashBankAccounts_Accounts_LinkedGeneralLedgerAccountId",
                        column: x => x.LinkedGeneralLedgerAccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashBankAccounts_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashBankAccounts_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashBankAccounts_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BankReconciliations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashBankAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReconciliationNumber = table.Column<string>(type: "text", nullable: false),
                    StatementStartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StatementEndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StatementOpeningBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    StatementClosingBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    BookBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    MatchedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    UnmatchedStatementAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    UnmatchedBookAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ReconciliationDifference = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankReconciliations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankReconciliations_CashBankAccounts_CashBankAccountId",
                        column: x => x.CashBankAccountId,
                        principalTable: "CashBankAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankReconciliations_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankReconciliations_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BankReconciliations_Users_CompletedByUserId",
                        column: x => x.CompletedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CashBankTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    CashBankAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionType = table.Column<int>(type: "integer", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "text", nullable: true),
                    DebitAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreditAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    RunningBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    SourceDocumentType = table.Column<string>(type: "text", nullable: true),
                    SourceDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceDocumentNumber = table.Column<string>(type: "text", nullable: true),
                    JournalEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsReconciled = table.Column<bool>(type: "boolean", nullable: false),
                    ReconciledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BankReconciliationId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashBankTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CashBankTransactions_BankReconciliations_BankReconciliation~",
                        column: x => x.BankReconciliationId,
                        principalTable: "BankReconciliations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CashBankTransactions_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashBankTransactions_CashBankAccounts_CashBankAccountId",
                        column: x => x.CashBankAccountId,
                        principalTable: "CashBankAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashBankTransactions_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashBankTransactions_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CashBankTransactions_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CashBankTransactions_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "BankStatementLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    BankReconciliationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashBankAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ValueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "text", nullable: true),
                    DebitAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreditAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IsMatched = table.Column<bool>(type: "boolean", nullable: false),
                    MatchedCashBankTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    MatchedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ImportHash = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankStatementLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankStatementLines_BankReconciliations_BankReconciliationId",
                        column: x => x.BankReconciliationId,
                        principalTable: "BankReconciliations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BankStatementLines_CashBankAccounts_CashBankAccountId",
                        column: x => x.CashBankAccountId,
                        principalTable: "CashBankAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankStatementLines_CashBankTransactions_MatchedCashBankTran~",
                        column: x => x.MatchedCashBankTransactionId,
                        principalTable: "CashBankTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_BankStatementLines_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InternalTransfers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransferNumber = table.Column<string>(type: "text", nullable: false),
                    SourceAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    DestinationAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransferDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ReferenceNumber = table.Column<string>(type: "text", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    SourceTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    DestinationTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    JournalEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InternalTransfers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InternalTransfers_CashBankAccounts_DestinationAccountId",
                        column: x => x.DestinationAccountId,
                        principalTable: "CashBankAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InternalTransfers_CashBankAccounts_SourceAccountId",
                        column: x => x.SourceAccountId,
                        principalTable: "CashBankAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InternalTransfers_CashBankTransactions_DestinationTransacti~",
                        column: x => x.DestinationTransactionId,
                        principalTable: "CashBankTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_InternalTransfers_CashBankTransactions_SourceTransactionId",
                        column: x => x.SourceTransactionId,
                        principalTable: "CashBankTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_InternalTransfers_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InternalTransfers_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_InternalTransfers_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InternalTransfers_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "BankTransactionMatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    BankReconciliationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BankStatementLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashBankTransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Difference = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    MatchedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    MatchedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankTransactionMatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankTransactionMatches_BankReconciliations_BankReconciliati~",
                        column: x => x.BankReconciliationId,
                        principalTable: "BankReconciliations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BankTransactionMatches_BankStatementLines_BankStatementLine~",
                        column: x => x.BankStatementLineId,
                        principalTable: "BankStatementLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BankTransactionMatches_CashBankTransactions_CashBankTransac~",
                        column: x => x.CashBankTransactionId,
                        principalTable: "CashBankTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactionMatches_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BankTransactionMatches_Users_MatchedByUserId",
                        column: x => x.MatchedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliations_CashBankAccountId",
                table: "BankReconciliations",
                column: "CashBankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliations_CompanyId",
                table: "BankReconciliations",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliations_CompletedByUserId",
                table: "BankReconciliations",
                column: "CompletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliations_TenantId_CashBankAccountId",
                table: "BankReconciliations",
                columns: new[] { "TenantId", "CashBankAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_BankReconciliations_TenantId_CompanyId_ReconciliationNumber",
                table: "BankReconciliations",
                columns: new[] { "TenantId", "CompanyId", "ReconciliationNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLines_BankReconciliationId",
                table: "BankStatementLines",
                column: "BankReconciliationId");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLines_CashBankAccountId",
                table: "BankStatementLines",
                column: "CashBankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLines_MatchedCashBankTransactionId",
                table: "BankStatementLines",
                column: "MatchedCashBankTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLines_TenantId_BankReconciliationId",
                table: "BankStatementLines",
                columns: new[] { "TenantId", "BankReconciliationId" });

            migrationBuilder.CreateIndex(
                name: "IX_BankStatementLines_TenantId_CashBankAccountId_ImportHash",
                table: "BankStatementLines",
                columns: new[] { "TenantId", "CashBankAccountId", "ImportHash" });

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactionMatches_BankReconciliationId",
                table: "BankTransactionMatches",
                column: "BankReconciliationId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactionMatches_BankStatementLineId",
                table: "BankTransactionMatches",
                column: "BankStatementLineId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactionMatches_CashBankTransactionId",
                table: "BankTransactionMatches",
                column: "CashBankTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactionMatches_MatchedByUserId",
                table: "BankTransactionMatches",
                column: "MatchedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactionMatches_TenantId_BankReconciliationId",
                table: "BankTransactionMatches",
                columns: new[] { "TenantId", "BankReconciliationId" });

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactionMatches_TenantId_BankStatementLineId",
                table: "BankTransactionMatches",
                columns: new[] { "TenantId", "BankStatementLineId" });

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactionMatches_TenantId_CashBankTransactionId",
                table: "BankTransactionMatches",
                columns: new[] { "TenantId", "CashBankTransactionId" });

            migrationBuilder.CreateIndex(
                name: "IX_CashBankAccounts_BranchId",
                table: "CashBankAccounts",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_CashBankAccounts_CompanyId",
                table: "CashBankAccounts",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CashBankAccounts_LinkedGeneralLedgerAccountId",
                table: "CashBankAccounts",
                column: "LinkedGeneralLedgerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CashBankAccounts_TenantId_CompanyId_AccountCode",
                table: "CashBankAccounts",
                columns: new[] { "TenantId", "CompanyId", "AccountCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashBankAccounts_TenantId_CompanyId_BranchId",
                table: "CashBankAccounts",
                columns: new[] { "TenantId", "CompanyId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_CashBankTransactions_BankReconciliationId",
                table: "CashBankTransactions",
                column: "BankReconciliationId");

            migrationBuilder.CreateIndex(
                name: "IX_CashBankTransactions_BranchId",
                table: "CashBankTransactions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_CashBankTransactions_CashBankAccountId",
                table: "CashBankTransactions",
                column: "CashBankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CashBankTransactions_CompanyId",
                table: "CashBankTransactions",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CashBankTransactions_CreatedByUserId",
                table: "CashBankTransactions",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CashBankTransactions_JournalEntryId",
                table: "CashBankTransactions",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_CashBankTransactions_TenantId_CashBankAccountId_Transaction~",
                table: "CashBankTransactions",
                columns: new[] { "TenantId", "CashBankAccountId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CashBankTransactions_TenantId_CompanyId_SourceDocumentType_~",
                table: "CashBankTransactions",
                columns: new[] { "TenantId", "CompanyId", "SourceDocumentType", "SourceDocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_CashBankTransactions_TenantId_JournalEntryId",
                table: "CashBankTransactions",
                columns: new[] { "TenantId", "JournalEntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_CompanyId",
                table: "InternalTransfers",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_CreatedByUserId",
                table: "InternalTransfers",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_DestinationAccountId",
                table: "InternalTransfers",
                column: "DestinationAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_DestinationTransactionId",
                table: "InternalTransfers",
                column: "DestinationTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_JournalEntryId",
                table: "InternalTransfers",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_SourceAccountId",
                table: "InternalTransfers",
                column: "SourceAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_SourceTransactionId",
                table: "InternalTransfers",
                column: "SourceTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_TenantId_CompanyId_TransferNumber",
                table: "InternalTransfers",
                columns: new[] { "TenantId", "CompanyId", "TransferNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_TenantId_DestinationAccountId",
                table: "InternalTransfers",
                columns: new[] { "TenantId", "DestinationAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_InternalTransfers_TenantId_SourceAccountId",
                table: "InternalTransfers",
                columns: new[] { "TenantId", "SourceAccountId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BankTransactionMatches");

            migrationBuilder.DropTable(
                name: "InternalTransfers");

            migrationBuilder.DropTable(
                name: "BankStatementLines");

            migrationBuilder.DropTable(
                name: "CashBankTransactions");

            migrationBuilder.DropTable(
                name: "BankReconciliations");

            migrationBuilder.DropTable(
                name: "CashBankAccounts");
        }
    }
}
