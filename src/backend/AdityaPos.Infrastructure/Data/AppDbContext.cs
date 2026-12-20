using System.Linq.Expressions;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Audit;
using AdityaPos.Core.Entities.Banking;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Common;
using AdityaPos.Core.Entities.Expenses;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Import;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Reconciliation;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Data;

public class AppDbContext : DbContext
{
    private readonly ICurrentTenantService _currentTenantService;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentTenantService currentTenantService)
        : base(options)
    {
        _currentTenantService = currentTenantService;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Counter> Counters => Set<Counter>();
    public DbSet<TenantSetting> TenantSettings => Set<TenantSetting>();
    public DbSet<TenantModule> TenantModules => Set<TenantModule>();
    public DbSet<TenantTaxSetting> TenantTaxSettings => Set<TenantTaxSetting>();
    public DbSet<TenantBranding> TenantBrandings => Set<TenantBranding>();
    public DbSet<TenantInventorySetting> TenantInventorySettings => Set<TenantInventorySetting>();
    public DbSet<BranchFeatureSetting> BranchFeatureSettings => Set<BranchFeatureSetting>();

    // Product Catalogue DbSets
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<SubCategory> SubCategories => Set<SubCategory>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<TaxRate> TaxRates => Set<TaxRate>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();
    public DbSet<ProductPrice> ProductPrices => Set<ProductPrice>();
    public DbSet<AttributeDefinition> AttributeDefinitions => Set<AttributeDefinition>();
    public DbSet<ProductAttributeValue> ProductAttributeValues => Set<ProductAttributeValue>();

    // Import Management DbSets
    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();
    public DbSet<ImportJobRow> ImportJobRows => Set<ImportJobRow>();
    public DbSet<ImportErrorLog> ImportErrorLogs => Set<ImportErrorLog>();

    // Inventory & Stock Ledger DbSets
    public DbSet<BranchStock> BranchStocks => Set<BranchStock>();
    public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();
    public DbSet<StockAdjustmentItem> StockAdjustmentItems => Set<StockAdjustmentItem>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockTransferItem> StockTransferItems => Set<StockTransferItem>();
    public DbSet<StockCount> StockCounts => Set<StockCount>();
    public DbSet<StockCountItem> StockCountItems => Set<StockCountItem>();
    public DbSet<StockAlert> StockAlerts => Set<StockAlert>();

    // Purchases DbSets
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierContact> SupplierContacts => Set<SupplierContact>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<PurchaseReceipt> PurchaseReceipts => Set<PurchaseReceipt>();
    public DbSet<PurchaseReceiptItem> PurchaseReceiptItems => Set<PurchaseReceiptItem>();
    public DbSet<SupplierReturn> SupplierReturns => Set<SupplierReturn>();
    public DbSet<SupplierReturnItem> SupplierReturnItems => Set<SupplierReturnItem>();
    public DbSet<SupplierPayment> SupplierPayments => Set<SupplierPayment>();
    public DbSet<SupplierInvoice> SupplierInvoices => Set<SupplierInvoice>();
    public DbSet<SupplierPaymentAllocation> SupplierPaymentAllocations => Set<SupplierPaymentAllocation>();
    public DbSet<SupplierPayableLedger> SupplierPayableLedgers => Set<SupplierPayableLedger>();

    // Sales & Billing DbSets
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerGstinVerificationHistory> CustomerGstinVerificationHistories => Set<CustomerGstinVerificationHistory>();
    public DbSet<GstinIntegrationStatus> GstinIntegrationStatuses => Set<GstinIntegrationStatus>();
    public DbSet<Estimate> Estimates => Set<Estimate>();
    public DbSet<EstimateItem> EstimateItems => Set<EstimateItem>();
    public DbSet<EstimateStatusHistory> EstimateStatusHistories => Set<EstimateStatusHistory>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<SalePayment> SalePayments => Set<SalePayment>();
    public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
    public DbSet<SalesReturnItem> SalesReturnItems => Set<SalesReturnItem>();
    public DbSet<InvoiceSequence> InvoiceSequences => Set<InvoiceSequence>();

    // Accounts Receivable DbSets
    public DbSet<CustomerReceivableLedger> CustomerReceivableLedgers => Set<CustomerReceivableLedger>();
    public DbSet<CustomerPayment> CustomerPayments => Set<CustomerPayment>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();

    // Reconciliation DbSets
    public DbSet<ReconciliationRun> ReconciliationRuns => Set<ReconciliationRun>();
    public DbSet<ReconciliationResult> ReconciliationResults => Set<ReconciliationResult>();

    // General Ledger & Double-Entry Accounting DbSets
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<JournalSequence> JournalSequences => Set<JournalSequence>();

    // Cash, Bank & Bank Reconciliation DbSets (Phase 8)
    public DbSet<CashBankAccount> CashBankAccounts => Set<CashBankAccount>();
    public DbSet<CashBankTransaction> CashBankTransactions => Set<CashBankTransaction>();
    public DbSet<InternalTransfer> InternalTransfers => Set<InternalTransfer>();
    public DbSet<BankReconciliation> BankReconciliations => Set<BankReconciliation>();
    public DbSet<BankStatementLine> BankStatementLines => Set<BankStatementLine>();
    public DbSet<BankTransactionMatch> BankTransactionMatches => Set<BankTransactionMatch>();

    // Expenses, Petty Cash & Daily Branch Closing DbSets (Phase 9)
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<ExpenseVoucher> ExpenseVouchers => Set<ExpenseVoucher>();
    public DbSet<PettyCashFund> PettyCashFunds => Set<PettyCashFund>();
    public DbSet<PettyCashTransaction> PettyCashTransactions => Set<PettyCashTransaction>();
    public DbSet<PettyCashCount> PettyCashCounts => Set<PettyCashCount>();
    public DbSet<DailyBranchClosing> DailyBranchClosings => Set<DailyBranchClosing>();
    public DbSet<CashDrawerAuditLog> CashDrawerAuditLogs => Set<CashDrawerAuditLog>();

    // Identity & Security DbSets
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserBranchAccess> UserBranchAccesses => Set<UserBranchAccess>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure UserRole composite key
        modelBuilder.Entity<UserRole>()
            .HasKey(ur => new { ur.UserId, ur.RoleId });

        // Configure RolePermission composite key
        modelBuilder.Entity<RolePermission>()
            .HasKey(rp => new { rp.RoleId, rp.PermissionId });

        // Organization Indexes
        modelBuilder.Entity<Tenant>()
            .HasIndex(t => t.Code)
            .IsUnique();

        modelBuilder.Entity<Company>()
            .HasIndex(c => new { c.TenantId, c.GSTIN });

        modelBuilder.Entity<Branch>()
            .HasIndex(b => new { b.TenantId, b.BranchCode })
            .IsUnique();

        modelBuilder.Entity<Branch>()
            .HasOne(b => b.Company)
            .WithMany(c => c.Branches)
            .HasForeignKey(b => b.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Counter>()
            .HasIndex(c => new { c.TenantId, c.BranchId, c.CounterCode })
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Permission>()
            .HasIndex(p => p.Code)
            .IsUnique();

        // Catalogue Indexes
        modelBuilder.Entity<Product>()
            .HasIndex(p => new { p.TenantId, p.Code })
            .IsUnique();

        modelBuilder.Entity<Product>()
            .HasIndex(p => new { p.TenantId, p.IsActive, p.Name });

        modelBuilder.Entity<ProductVariant>()
            .HasIndex(v => new { v.TenantId, v.SKU })
            .IsUnique();

        modelBuilder.Entity<ProductVariant>()
            .HasIndex(v => new { v.TenantId, v.PrimaryBarcode });

        modelBuilder.Entity<ProductVariant>()
            .HasIndex(v => new { v.TenantId, v.ProductId, v.IsActive });

        modelBuilder.Entity<Category>()
            .HasIndex(c => new { c.TenantId, c.Code })
            .IsUnique();

        modelBuilder.Entity<Brand>()
            .HasIndex(b => new { b.TenantId, b.Code })
            .IsUnique();

        modelBuilder.Entity<Unit>()
            .HasIndex(u => new { u.TenantId, u.Code })
            .IsUnique();

        modelBuilder.Entity<ProductBarcode>()
            .HasIndex(b => new { b.TenantId, b.Barcode })
            .IsUnique();

        // Inventory Indexes
        modelBuilder.Entity<BranchStock>(entity =>
        {
            entity.HasIndex(s => new { s.TenantId, s.BranchId, s.ProductVariantId })
                .IsUnique();
            entity.HasIndex(bs => new { bs.TenantId, bs.CompanyId, bs.BranchId });
            entity.HasIndex(bs => new { bs.TenantId, bs.ProductId });
            entity.HasIndex(bs => new { bs.BranchId, bs.CurrentStock, bs.MinStockLevel });

            entity.HasOne(d => d.Company)
                .WithMany()
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.Product)
                .WithMany()
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(e => e.Version)
                .IsConcurrencyToken();
        });

        modelBuilder.Entity<StockTransaction>(entity =>
        {
            entity.HasIndex(t => new { t.TenantId, t.BranchId, t.ProductVariantId, t.TransactionDate });
            entity.HasIndex(t => new { t.TenantId, t.CompanyId, t.TransactionDate });
            entity.HasIndex(t => new { t.TenantId, t.ProductId, t.TransactionDate });
            entity.HasIndex(t => new { t.TenantId, t.SourceDocumentType, t.SourceDocumentId });
            entity.HasIndex(t => new { t.TenantId, t.TransactionDate });

            entity.HasOne(d => d.Company)
                .WithMany()
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.Product)
                .WithMany()
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockAdjustment>()
            .HasIndex(a => new { a.TenantId, a.AdjustmentNumber })
            .IsUnique();

        modelBuilder.Entity<StockTransfer>(entity =>
        {
            entity.HasIndex(t => new { t.TenantId, t.TransferNumber })
                .IsUnique();

            entity.HasIndex(t => new { t.TenantId, t.Status });
            entity.HasIndex(t => new { t.TenantId, t.TransferType });
            entity.HasIndex(t => new { t.TenantId, t.SourceBranchId });
            entity.HasIndex(t => new { t.TenantId, t.DestinationBranchId });

            entity.HasOne(t => t.SourceBranch)
                .WithMany()
                .HasForeignKey(t => t.SourceBranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.DestinationBranch)
                .WithMany()
                .HasForeignKey(t => t.DestinationBranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.SourceCompany)
                .WithMany()
                .HasForeignKey(t => t.SourceCompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.DestinationCompany)
                .WithMany()
                .HasForeignKey(t => t.DestinationCompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockTransferItem>(entity =>
        {
            entity.HasOne(i => i.StockTransfer)
                .WithMany(t => t.Items)
                .HasForeignKey(i => i.StockTransferId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(i => i.ProductVariant)
                .WithMany()
                .HasForeignKey(i => i.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockCount>()
            .HasIndex(c => new { c.TenantId, c.CountNumber })
            .IsUnique();

        // Purchases Indexes
        modelBuilder.Entity<Supplier>()
            .HasIndex(s => new { s.TenantId, s.Code })
            .IsUnique();

        modelBuilder.Entity<PurchaseOrder>()
            .HasIndex(p => new { p.TenantId, p.OrderNumber })
            .IsUnique();

        modelBuilder.Entity<PurchaseReceipt>()
            .HasIndex(p => new { p.TenantId, p.ReceiptNumber })
            .IsUnique();

        modelBuilder.Entity<SupplierReturn>()
            .HasIndex(r => new { r.TenantId, r.ReturnNumber })
            .IsUnique();

        modelBuilder.Entity<SupplierPayment>()
            .HasIndex(p => new { p.TenantId, p.PaymentNumber })
            .IsUnique();

        // Sales Indexes
        modelBuilder.Entity<Customer>()
            .HasIndex(c => new { c.TenantId, c.Code })
            .IsUnique();

        modelBuilder.Entity<Customer>()
            .HasIndex(c => new { c.TenantId, c.Phone });

        modelBuilder.Entity<Customer>()
            .HasIndex(c => new { c.TenantId, c.CompanyId, c.GSTIN });

        modelBuilder.Entity<Customer>()
            .HasOne(c => c.Company)
            .WithMany()
            .HasForeignKey(c => c.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CustomerGstinVerificationHistory>(entity =>
        {
            entity.HasIndex(h => new { h.TenantId, h.CompanyId, h.CustomerId, h.VerifiedAt });
            entity.HasIndex(h => new { h.TenantId, h.CompanyId, h.GstinQueried });
            entity.HasIndex(h => new { h.TenantId, h.VerifiedAt });

            entity.Property(h => h.GstinQueried).HasMaxLength(15);

            entity.HasOne(h => h.Company)
                .WithMany()
                .HasForeignKey(h => h.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(h => h.Branch)
                .WithMany()
                .HasForeignKey(h => h.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(h => h.Customer)
                .WithMany(c => c.GstinVerifications)
                .HasForeignKey(h => h.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<GstinIntegrationStatus>(entity =>
        {
            entity.HasIndex(s => s.TenantId).IsUnique();
        });

        modelBuilder.Entity<Estimate>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.EstimateNumber }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.BranchId, e.Status, e.EstimateDate });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CustomerId, e.EstimateDate });
            entity.HasIndex(e => new { e.TenantId, e.ValidUntil, e.Status });

            entity.HasOne(e => e.Company)
                .WithMany()
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Branch)
                .WithMany()
                .HasForeignKey(e => e.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Customer)
                .WithMany()
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.PreparedByUser)
                .WithMany()
                .HasForeignKey(e => e.PreparedByUserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.ConvertedSale)
                .WithMany()
                .HasForeignKey(e => e.ConvertedSaleId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<EstimateItem>(entity =>
        {
            entity.HasIndex(i => new { i.TenantId, i.EstimateId });
            entity.HasOne(i => i.Estimate)
                .WithMany(e => e.Items)
                .HasForeignKey(i => i.EstimateId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(i => i.ProductVariant)
                .WithMany()
                .HasForeignKey(i => i.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EstimateStatusHistory>(entity =>
        {
            entity.HasIndex(h => new { h.TenantId, h.EstimateId, h.ChangedAt });
            entity.HasOne(h => h.Estimate)
                .WithMany(e => e.StatusHistories)
                .HasForeignKey(h => h.EstimateId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Sale>()
            .HasIndex(s => new { s.TenantId, s.InvoiceNumber })
            .IsUnique();

        modelBuilder.Entity<Sale>()
            .HasIndex(s => new { s.TenantId, s.BranchId, s.InvoiceDate, s.Status });

        modelBuilder.Entity<Sale>()
            .HasIndex(s => new { s.TenantId, s.CompanyId, s.InvoiceDate, s.Status });

        modelBuilder.Entity<Sale>()
            .HasIndex(s => new { s.TenantId, s.Status, s.InvoiceDate });

        modelBuilder.Entity<Sale>()
            .HasOne(s => s.Company)
            .WithMany()
            .HasForeignKey(s => s.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Sale>()
            .HasOne(s => s.Branch)
            .WithMany()
            .HasForeignKey(s => s.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SaleItem>()
            .HasIndex(si => new { si.TenantId, si.SaleId });

        modelBuilder.Entity<SaleItem>()
            .HasIndex(si => new { si.TenantId, si.ProductVariantId });

        modelBuilder.Entity<SalesReturn>(entity =>
        {
            entity.HasIndex(r => new { r.TenantId, r.ReturnNumber })
                .IsUnique();
            entity.HasIndex(r => new { r.TenantId, r.CompanyId, r.ReturnDate });
            entity.HasIndex(r => new { r.TenantId, r.BranchId, r.ReturnDate });
            entity.HasIndex(r => new { r.TenantId, r.OriginalSaleId });
            entity.HasIndex(r => new { r.TenantId, r.CustomerPhone });

            entity.Property(r => r.RefundAmount).HasPrecision(18, 2);
            entity.Property(r => r.ExchangeAmount).HasPrecision(18, 2);
            entity.Property(r => r.NetSettlementAmount).HasPrecision(18, 2);
            entity.Property(r => r.ReturnItemsTaxable).HasPrecision(18, 2);
            entity.Property(r => r.ReturnItemsCgst).HasPrecision(18, 2);
            entity.Property(r => r.ReturnItemsSgst).HasPrecision(18, 2);
            entity.Property(r => r.ReturnItemsIgst).HasPrecision(18, 2);
            entity.Property(r => r.ReturnItemsTotalTax).HasPrecision(18, 2);

            entity.HasOne(r => r.Company)
                .WithMany()
                .HasForeignKey(r => r.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Customer)
                .WithMany()
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.ExchangeSale)
                .WithMany()
                .HasForeignKey(r => r.ExchangeSaleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SalesReturnItem>(entity =>
        {
            entity.Property(ri => ri.TaxRatePercentage).HasPrecision(5, 2);
            entity.Property(ri => ri.TaxableAmount).HasPrecision(18, 2);
            entity.Property(ri => ri.CgstAmount).HasPrecision(18, 2);
            entity.Property(ri => ri.SgstAmount).HasPrecision(18, 2);
            entity.Property(ri => ri.IgstAmount).HasPrecision(18, 2);
            entity.Property(ri => ri.TotalTaxAmount).HasPrecision(18, 2);
            entity.Property(ri => ri.RefundAmount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<InvoiceSequence>()
            .HasIndex(s => new { s.TenantId, s.CompanyId, s.BranchId, s.DocumentType, s.FinancialYear })
            .IsUnique();

        modelBuilder.Entity<InvoiceSequence>()
            .HasOne(s => s.Company)
            .WithMany()
            .HasForeignKey(s => s.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<InvoiceSequence>()
            .HasOne(s => s.Branch)
            .WithMany()
            .HasForeignKey(s => s.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        // Accounts Receivable Indexes and Relationships
        modelBuilder.Entity<CustomerReceivableLedger>(entity =>
        {
            entity.HasIndex(l => new { l.TenantId, l.CustomerId, l.EntryDate });
            entity.HasIndex(l => new { l.TenantId, l.CompanyId, l.EntryDate });
            entity.HasIndex(l => new { l.TenantId, l.SaleId });
            entity.HasIndex(l => new { l.TenantId, l.CustomerPaymentId });

            entity.HasOne(l => l.Customer)
                .WithMany(c => c.LedgerEntries)
                .HasForeignKey(l => l.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Company)
                .WithMany()
                .HasForeignKey(l => l.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Branch)
                .WithMany()
                .HasForeignKey(l => l.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Sale)
                .WithMany(s => s.LedgerEntries)
                .HasForeignKey(l => l.SaleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.CustomerPayment)
                .WithMany(p => p.LedgerEntries)
                .HasForeignKey(l => l.CustomerPaymentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.SalesReturn)
                .WithMany()
                .HasForeignKey(l => l.SalesReturnId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CustomerPayment>(entity =>
        {
            entity.HasIndex(p => new { p.TenantId, p.PaymentNumber })
                .IsUnique();

            entity.HasIndex(p => new { p.TenantId, p.CustomerId, p.PaymentDate });
            entity.HasIndex(p => new { p.TenantId, p.CompanyId, p.PaymentDate });
            entity.HasIndex(p => new { p.TenantId, p.BranchId, p.PaymentDate });
            entity.HasIndex(p => new { p.TenantId, p.Status });

            entity.HasOne(p => p.Customer)
                .WithMany(c => c.Payments)
                .HasForeignKey(p => p.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.Company)
                .WithMany()
                .HasForeignKey(p => p.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.Branch)
                .WithMany()
                .HasForeignKey(p => p.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentAllocation>(entity =>
        {
            entity.HasIndex(a => new { a.TenantId, a.CustomerPaymentId });
            entity.HasIndex(a => new { a.TenantId, a.SaleId });

            entity.HasOne(a => a.CustomerPayment)
                .WithMany(p => p.Allocations)
                .HasForeignKey(a => a.CustomerPaymentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.Sale)
                .WithMany(s => s.PaymentAllocations)
                .HasForeignKey(a => a.SaleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Accounts Payable (Supplier AP) Configuration
        modelBuilder.Entity<SupplierInvoice>(entity =>
        {
            entity.Property(i => i.SubTotal).HasPrecision(18, 2);
            entity.Property(i => i.DiscountAmount).HasPrecision(18, 2);
            entity.Property(i => i.TaxableAmount).HasPrecision(18, 2);
            entity.Property(i => i.TaxAmount).HasPrecision(18, 2);
            entity.Property(i => i.OtherCharges).HasPrecision(18, 2);
            entity.Property(i => i.GrandTotal).HasPrecision(18, 2);
            entity.Property(i => i.PaidAmount).HasPrecision(18, 2);
            entity.Property(i => i.BalanceDue).HasPrecision(18, 2);

            entity.HasIndex(i => new { i.TenantId, i.CompanyId, i.SupplierId, i.SupplierInvoiceNumber })
                .IsUnique();
            entity.HasIndex(i => new { i.TenantId, i.InternalInvoiceNumber });
            entity.HasIndex(i => new { i.TenantId, i.CompanyId, i.InvoiceDate });
            entity.HasIndex(i => new { i.TenantId, i.BranchId, i.InvoiceDate });
            entity.HasIndex(i => new { i.TenantId, i.Status });

            entity.HasOne(i => i.Supplier)
                .WithMany(s => s.SupplierInvoices)
                .HasForeignKey(i => i.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.Company)
                .WithMany()
                .HasForeignKey(i => i.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.Branch)
                .WithMany()
                .HasForeignKey(i => i.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.PurchaseReceipt)
                .WithMany()
                .HasForeignKey(i => i.PurchaseReceiptId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SupplierPayment>(entity =>
        {
            entity.Property(p => p.Amount).HasPrecision(18, 2);
            entity.Property(p => p.AllocatedAmount).HasPrecision(18, 2);
            entity.Property(p => p.UnallocatedAmount).HasPrecision(18, 2);

            entity.HasIndex(p => new { p.TenantId, p.PaymentNumber });
            entity.HasIndex(p => new { p.TenantId, p.SupplierId, p.PaymentDate });
            entity.HasIndex(p => new { p.TenantId, p.CompanyId, p.PaymentDate });
            entity.HasIndex(p => new { p.TenantId, p.BranchId, p.PaymentDate });
            entity.HasIndex(p => new { p.TenantId, p.Status });

            entity.HasOne(p => p.Supplier)
                .WithMany(s => s.SupplierPayments)
                .HasForeignKey(p => p.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.Company)
                .WithMany()
                .HasForeignKey(p => p.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.Branch)
                .WithMany()
                .HasForeignKey(p => p.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SupplierPaymentAllocation>(entity =>
        {
            entity.Property(a => a.AllocatedAmount).HasPrecision(18, 2);

            entity.HasIndex(a => new { a.TenantId, a.SupplierPaymentId });
            entity.HasIndex(a => new { a.TenantId, a.SupplierInvoiceId });

            entity.HasOne(a => a.SupplierPayment)
                .WithMany(p => p.Allocations)
                .HasForeignKey(a => a.SupplierPaymentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.SupplierInvoice)
                .WithMany(i => i.PaymentAllocations)
                .HasForeignKey(a => a.SupplierInvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SupplierPayableLedger>(entity =>
        {
            entity.Property(l => l.DebitAmount).HasPrecision(18, 2);
            entity.Property(l => l.CreditAmount).HasPrecision(18, 2);
            entity.Property(l => l.RunningBalance).HasPrecision(18, 2);

            entity.HasIndex(l => new { l.TenantId, l.SupplierId, l.EntryDate });
            entity.HasIndex(l => new { l.TenantId, l.CompanyId, l.EntryDate });
            entity.HasIndex(l => new { l.TenantId, l.BranchId, l.EntryDate });
            entity.HasIndex(l => new { l.TenantId, l.SupplierInvoiceId });
            entity.HasIndex(l => new { l.TenantId, l.SupplierPaymentId });
            entity.HasIndex(l => new { l.TenantId, l.SupplierReturnId });

            entity.HasOne(l => l.Supplier)
                .WithMany(s => s.PayableLedgers)
                .HasForeignKey(l => l.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Company)
                .WithMany()
                .HasForeignKey(l => l.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Branch)
                .WithMany()
                .HasForeignKey(l => l.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.SupplierInvoice)
                .WithMany(i => i.LedgerEntries)
                .HasForeignKey(l => l.SupplierInvoiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.SupplierPayment)
                .WithMany(p => p.LedgerEntries)
                .HasForeignKey(l => l.SupplierPaymentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.SupplierReturn)
                .WithMany()
                .HasForeignKey(l => l.SupplierReturnId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReconciliationRun>(entity =>
        {
            entity.Property(r => r.TotalFinancialDiscrepancy).HasPrecision(18, 2);
            entity.Property(r => r.TotalInventoryDiscrepancy).HasPrecision(18, 2);

            entity.HasIndex(r => new { r.TenantId, r.RunNumber }).IsUnique();
            entity.HasIndex(r => new { r.TenantId, r.StartedAt });
            entity.HasIndex(r => new { r.TenantId, r.CompanyId, r.StartedAt });

            entity.HasOne(r => r.Company)
                .WithMany()
                .HasForeignKey(r => r.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Branch)
                .WithMany()
                .HasForeignKey(r => r.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.StartedByUser)
                .WithMany()
                .HasForeignKey(r => r.StartedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(r => r.Results)
                .WithOne(res => res.ReconciliationRun)
                .HasForeignKey(res => res.ReconciliationRunId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReconciliationResult>(entity =>
        {
            entity.Property(r => r.ExpectedValue).HasPrecision(18, 2);
            entity.Property(r => r.ActualValue).HasPrecision(18, 2);
            entity.Property(r => r.Discrepancy).HasPrecision(18, 2);

            entity.HasIndex(r => new { r.TenantId, r.ReconciliationRunId, r.Category });
            entity.HasIndex(r => new { r.TenantId, r.CompanyId, r.Severity });
            entity.HasIndex(r => new { r.TenantId, r.BranchId, r.Severity });

            entity.HasOne(r => r.Company)
                .WithMany()
                .HasForeignKey(r => r.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Branch)
                .WithMany()
                .HasForeignKey(r => r.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Phase 7: General Ledger Entity Configurations
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasIndex(a => new { a.TenantId, a.CompanyId, a.AccountCode })
                .IsUnique();

            entity.HasIndex(a => new { a.TenantId, a.CompanyId, a.AccountType });

            entity.HasOne(a => a.Company)
                .WithMany()
                .HasForeignKey(a => a.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.ParentAccount)
                .WithMany(p => p.SubAccounts)
                .HasForeignKey(a => a.ParentAccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<JournalEntry>(entity =>
        {
            entity.HasIndex(j => new { j.TenantId, j.JournalNumber })
                .IsUnique();

            entity.HasIndex(j => new { j.TenantId, j.CompanyId, j.JournalDate });

            entity.HasIndex(j => new { j.TenantId, j.CompanyId, j.SourceDocumentType, j.SourceDocumentId });

            entity.Property(j => j.TotalDebit).HasPrecision(18, 2);
            entity.Property(j => j.TotalCredit).HasPrecision(18, 2);

            entity.HasOne(j => j.Company)
                .WithMany()
                .HasForeignKey(j => j.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(j => j.Branch)
                .WithMany()
                .HasForeignKey(j => j.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(j => j.CreatedByUser)
                .WithMany()
                .HasForeignKey(j => j.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(j => j.PostedByUser)
                .WithMany()
                .HasForeignKey(j => j.PostedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(j => j.ReversalOf)
                .WithMany()
                .HasForeignKey(j => j.ReversalOfJournalEntryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(j => j.Lines)
                .WithOne(l => l.JournalEntry)
                .HasForeignKey(l => l.JournalEntryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JournalLine>(entity =>
        {
            entity.HasIndex(l => new { l.TenantId, l.JournalEntryId });
            entity.HasIndex(l => new { l.TenantId, l.AccountId });
            entity.HasIndex(l => new { l.TenantId, l.CustomerId });
            entity.HasIndex(l => new { l.TenantId, l.SupplierId });

            entity.Property(l => l.DebitAmount).HasPrecision(18, 2);
            entity.Property(l => l.CreditAmount).HasPrecision(18, 2);

            entity.HasOne(l => l.Account)
                .WithMany(a => a.JournalLines)
                .HasForeignKey(l => l.AccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Customer)
                .WithMany()
                .HasForeignKey(l => l.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Supplier)
                .WithMany()
                .HasForeignKey(l => l.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Branch)
                .WithMany()
                .HasForeignKey(l => l.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<JournalSequence>(entity =>
        {
            entity.HasIndex(s => new { s.TenantId, s.CompanyId, s.Year })
                .IsUnique();

            entity.HasOne(s => s.Company)
                .WithMany()
                .HasForeignKey(s => s.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ==========================================
        // PHASE 8: CASH, BANK & BANK RECONCILIATION
        // ==========================================

        modelBuilder.Entity<CashBankAccount>(entity =>
        {
            entity.HasIndex(a => new { a.TenantId, a.CompanyId, a.AccountCode })
                .IsUnique();
            entity.HasIndex(a => new { a.TenantId, a.CompanyId, a.BranchId });

            entity.Property(a => a.OpeningBalance).HasPrecision(18, 2);
            entity.Property(a => a.CurrentBalance).HasPrecision(18, 2);

            entity.HasOne(a => a.Company)
                .WithMany()
                .HasForeignKey(a => a.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Branch)
                .WithMany()
                .HasForeignKey(a => a.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.LinkedGeneralLedgerAccount)
                .WithMany()
                .HasForeignKey(a => a.LinkedGeneralLedgerAccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CashBankTransaction>(entity =>
        {
            entity.HasIndex(t => new { t.TenantId, t.CashBankAccountId, t.TransactionDate });
            entity.HasIndex(t => new { t.TenantId, t.CompanyId, t.SourceDocumentType, t.SourceDocumentId });
            entity.HasIndex(t => new { t.TenantId, t.JournalEntryId });

            entity.Property(t => t.DebitAmount).HasPrecision(18, 2);
            entity.Property(t => t.CreditAmount).HasPrecision(18, 2);
            entity.Property(t => t.RunningBalance).HasPrecision(18, 2);

            entity.HasOne(t => t.CashBankAccount)
                .WithMany(a => a.Transactions)
                .HasForeignKey(t => t.CashBankAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Company)
                .WithMany()
                .HasForeignKey(t => t.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Branch)
                .WithMany()
                .HasForeignKey(t => t.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.JournalEntry)
                .WithMany()
                .HasForeignKey(t => t.JournalEntryId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(t => t.BankReconciliation)
                .WithMany()
                .HasForeignKey(t => t.BankReconciliationId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<InternalTransfer>(entity =>
        {
            entity.HasIndex(tr => new { tr.TenantId, tr.CompanyId, tr.TransferNumber })
                .IsUnique();
            entity.HasIndex(tr => new { tr.TenantId, tr.SourceAccountId });
            entity.HasIndex(tr => new { tr.TenantId, tr.DestinationAccountId });

            entity.Property(tr => tr.Amount).HasPrecision(18, 2);

            entity.HasOne(tr => tr.Company)
                .WithMany()
                .HasForeignKey(tr => tr.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(tr => tr.SourceAccount)
                .WithMany()
                .HasForeignKey(tr => tr.SourceAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(tr => tr.DestinationAccount)
                .WithMany()
                .HasForeignKey(tr => tr.DestinationAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(tr => tr.SourceTransaction)
                .WithMany()
                .HasForeignKey(tr => tr.SourceTransactionId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(tr => tr.DestinationTransaction)
                .WithMany()
                .HasForeignKey(tr => tr.DestinationTransactionId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(tr => tr.JournalEntry)
                .WithMany()
                .HasForeignKey(tr => tr.JournalEntryId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<BankReconciliation>(entity =>
        {
            entity.HasIndex(br => new { br.TenantId, br.CompanyId, br.ReconciliationNumber })
                .IsUnique();
            entity.HasIndex(br => new { br.TenantId, br.CashBankAccountId });

            entity.Property(br => br.StatementOpeningBalance).HasPrecision(18, 2);
            entity.Property(br => br.StatementClosingBalance).HasPrecision(18, 2);
            entity.Property(br => br.BookBalance).HasPrecision(18, 2);
            entity.Property(br => br.MatchedAmount).HasPrecision(18, 2);
            entity.Property(br => br.UnmatchedStatementAmount).HasPrecision(18, 2);
            entity.Property(br => br.UnmatchedBookAmount).HasPrecision(18, 2);
            entity.Property(br => br.ReconciliationDifference).HasPrecision(18, 2);

            entity.HasOne(br => br.Company)
                .WithMany()
                .HasForeignKey(br => br.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(br => br.CashBankAccount)
                .WithMany(a => a.Reconciliations)
                .HasForeignKey(br => br.CashBankAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(br => br.StatementLines)
                .WithOne(sl => sl.BankReconciliation)
                .HasForeignKey(sl => sl.BankReconciliationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(br => br.Matches)
                .WithOne(m => m.BankReconciliation)
                .HasForeignKey(m => m.BankReconciliationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BankStatementLine>(entity =>
        {
            entity.HasIndex(sl => new { sl.TenantId, sl.BankReconciliationId });
            entity.HasIndex(sl => new { sl.TenantId, sl.CashBankAccountId, sl.ImportHash });

            entity.Property(sl => sl.DebitAmount).HasPrecision(18, 2);
            entity.Property(sl => sl.CreditAmount).HasPrecision(18, 2);
            entity.Property(sl => sl.BalanceAfter).HasPrecision(18, 2);

            entity.HasOne(sl => sl.CashBankAccount)
                .WithMany()
                .HasForeignKey(sl => sl.CashBankAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(sl => sl.MatchedCashBankTransaction)
                .WithMany()
                .HasForeignKey(sl => sl.MatchedCashBankTransactionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<BankTransactionMatch>(entity =>
        {
            entity.HasIndex(m => new { m.TenantId, m.BankReconciliationId });
            entity.HasIndex(m => new { m.TenantId, m.BankStatementLineId });
            entity.HasIndex(m => new { m.TenantId, m.CashBankTransactionId });

            entity.Property(m => m.MatchedAmount).HasPrecision(18, 2);
            entity.Property(m => m.Difference).HasPrecision(18, 2);

            entity.HasOne(m => m.BankStatementLine)
                .WithMany()
                .HasForeignKey(m => m.BankStatementLineId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(m => m.CashBankTransaction)
                .WithMany()
                .HasForeignKey(m => m.CashBankTransactionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ==========================================
        // PHASE 9: EXPENSES, PETTY CASH & DAILY CLOSING CONFIGURATIONS
        // ==========================================

        modelBuilder.Entity<ExpenseCategory>(entity =>
        {
            entity.HasIndex(c => new { c.TenantId, c.CompanyId, c.CategoryCode }).IsUnique();
            entity.HasIndex(c => new { c.TenantId, c.BranchId });

            entity.HasOne(c => c.Company)
                .WithMany()
                .HasForeignKey(c => c.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Branch)
                .WithMany()
                .HasForeignKey(c => c.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.LinkedGeneralLedgerAccount)
                .WithMany()
                .HasForeignKey(c => c.LinkedGeneralLedgerAccountId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ExpenseVoucher>(entity =>
        {
            entity.HasIndex(v => new { v.TenantId, v.CompanyId, v.VoucherNumber }).IsUnique();
            entity.HasIndex(v => new { v.TenantId, v.CompanyId, v.BranchId, v.ExpenseDate });
            entity.HasIndex(v => new { v.TenantId, v.Status });

            entity.Property(v => v.Amount).HasPrecision(18, 2);
            entity.Property(v => v.TaxableAmount).HasPrecision(18, 2);
            entity.Property(v => v.CgstAmount).HasPrecision(18, 2);
            entity.Property(v => v.SgstAmount).HasPrecision(18, 2);
            entity.Property(v => v.IgstAmount).HasPrecision(18, 2);

            entity.HasOne(v => v.Company)
                .WithMany()
                .HasForeignKey(v => v.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.Branch)
                .WithMany()
                .HasForeignKey(v => v.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.ExpenseCategory)
                .WithMany(c => c.Vouchers)
                .HasForeignKey(v => v.ExpenseCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.CashBankAccount)
                .WithMany()
                .HasForeignKey(v => v.CashBankAccountId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(v => v.JournalEntry)
                .WithMany()
                .HasForeignKey(v => v.JournalEntryId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(v => v.CashBankTransaction)
                .WithMany()
                .HasForeignKey(v => v.CashBankTransactionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PettyCashFund>(entity =>
        {
            entity.HasIndex(f => new { f.TenantId, f.CompanyId, f.BranchId });

            entity.Property(f => f.OpeningFloat).HasPrecision(18, 2);
            entity.Property(f => f.CurrentBalance).HasPrecision(18, 2);

            entity.HasOne(f => f.Company)
                .WithMany()
                .HasForeignKey(f => f.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(f => f.Branch)
                .WithMany()
                .HasForeignKey(f => f.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(f => f.LinkedCashBankAccount)
                .WithMany()
                .HasForeignKey(f => f.LinkedCashBankAccountId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PettyCashTransaction>(entity =>
        {
            entity.HasIndex(t => new { t.TenantId, t.PettyCashFundId, t.TransactionDate });

            entity.Property(t => t.Amount).HasPrecision(18, 2);
            entity.Property(t => t.RunningBalance).HasPrecision(18, 2);

            entity.HasOne(t => t.PettyCashFund)
                .WithMany(f => f.Transactions)
                .HasForeignKey(t => t.PettyCashFundId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(t => t.ExpenseVoucher)
                .WithMany()
                .HasForeignKey(t => t.ExpenseVoucherId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PettyCashCount>(entity =>
        {
            entity.HasIndex(c => new { c.TenantId, c.PettyCashFundId, c.CountDate });

            entity.Property(c => c.OpeningFloat).HasPrecision(18, 2);
            entity.Property(c => c.TotalReplenishments).HasPrecision(18, 2);
            entity.Property(c => c.TotalDisbursements).HasPrecision(18, 2);
            entity.Property(c => c.ExpectedCash).HasPrecision(18, 2);
            entity.Property(c => c.PhysicalCashCount).HasPrecision(18, 2);
            entity.Property(c => c.Discrepancy).HasPrecision(18, 2);

            entity.HasOne(c => c.PettyCashFund)
                .WithMany(f => f.Counts)
                .HasForeignKey(c => c.PettyCashFundId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DailyBranchClosing>(entity =>
        {
            entity.HasIndex(c => new { c.TenantId, c.CompanyId, c.BranchId, c.ClosingDate }).IsUnique();
            entity.HasIndex(c => new { c.TenantId, c.ClosingNumber }).IsUnique();

            entity.Property(c => c.OpeningCash).HasPrecision(18, 2);
            entity.Property(c => c.CashSales).HasPrecision(18, 2);
            entity.Property(c => c.CashCustomerReceipts).HasPrecision(18, 2);
            entity.Property(c => c.CashSupplierPayments).HasPrecision(18, 2);
            entity.Property(c => c.CashExpenses).HasPrecision(18, 2);
            entity.Property(c => c.CashDeposits).HasPrecision(18, 2);
            entity.Property(c => c.CashWithdrawals).HasPrecision(18, 2);
            entity.Property(c => c.CashAdditions).HasPrecision(18, 2);
            entity.Property(c => c.CashRemovals).HasPrecision(18, 2);
            entity.Property(c => c.ExpectedClosingCash).HasPrecision(18, 2);
            entity.Property(c => c.PhysicalCashCount).HasPrecision(18, 2);
            entity.Property(c => c.Discrepancy).HasPrecision(18, 2);

            entity.HasOne(c => c.Company)
                .WithMany()
                .HasForeignKey(c => c.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Branch)
                .WithMany()
                .HasForeignKey(c => c.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(c => c.DrawerAuditLogs)
                .WithOne(l => l.DailyBranchClosing)
                .HasForeignKey(l => l.DailyBranchClosingId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<CashDrawerAuditLog>(entity =>
        {
            entity.HasIndex(l => new { l.TenantId, l.CompanyId, l.BranchId, l.ActionDate });

            entity.Property(l => l.Amount).HasPrecision(18, 2);
            entity.Property(l => l.RunningBalance).HasPrecision(18, 2);

            entity.HasOne(l => l.Company)
                .WithMany()
                .HasForeignKey(l => l.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(l => l.Branch)
                .WithMany()
                .HasForeignKey(l => l.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // BranchFeatureSetting configuration
        modelBuilder.Entity<BranchFeatureSetting>(entity =>
        {
            entity.Property(f => f.FeatureKey).HasMaxLength(100).IsRequired();
            entity.HasIndex(f => new { f.TenantId, f.BranchId, f.FeatureKey });
            entity.HasOne(f => f.Tenant)
                .WithMany()
                .HasForeignKey(f => f.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(f => f.Branch)
                .WithMany()
                .HasForeignKey(f => f.BranchId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(p => p.AliasName).HasMaxLength(200);
        });

        // Apply Global Query Filters for ITenantScoped and Soft Delete
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;

            // Soft delete filter
            if (typeof(BaseEntity).IsAssignableFrom(clrType))
            {
                var parameter = Expression.Parameter(clrType, "e");
                var isDeletedProp = Expression.Property(parameter, nameof(BaseEntity.IsDeleted));
                var notDeleted = Expression.Equal(isDeletedProp, Expression.Constant(false));

                // Multi-tenancy filter if entity implements ITenantScoped
                if (typeof(ITenantScoped).IsAssignableFrom(clrType))
                {
                    var tenantIdProp = Expression.Property(parameter, nameof(ITenantScoped.TenantId));
                    var currentTenantExpr = Expression.Property(
                        Expression.Constant(this),
                        nameof(CurrentTenantId));

                    var nullCheck = Expression.Equal(currentTenantExpr, Expression.Constant(null, typeof(Guid?)));
                    var nullableTenantId = Expression.Convert(tenantIdProp, typeof(Guid?));
                    var tenantMatch = Expression.Equal(currentTenantExpr, nullableTenantId);

                    var tenantFilter = Expression.OrElse(nullCheck, tenantMatch);
                    var combinedFilter = Expression.AndAlso(notDeleted, tenantFilter);

                    var lambda = Expression.Lambda(combinedFilter, parameter);
                    modelBuilder.Entity(clrType).HasQueryFilter(lambda);
                }
                else
                {
                    var lambda = Expression.Lambda(notDeleted, parameter);
                    modelBuilder.Entity(clrType).HasQueryFilter(lambda);
                }
            }
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    public Guid? CurrentTenantId => _currentTenantService.TenantId;

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries();

        foreach (var entry in entries)
        {
            if (entry.Entity is BaseEntity baseEntity)
            {
                if (entry.State == EntityState.Added)
                {
                    baseEntity.CreatedAt = DateTime.UtcNow;
                }
                else if (entry.State == EntityState.Modified)
                {
                    baseEntity.UpdatedAt = DateTime.UtcNow;
                }
            }

            if (entry.Entity is ITenantScoped tenantScoped && entry.State == EntityState.Added)
            {
                if (tenantScoped.TenantId == Guid.Empty && _currentTenantService.TenantId.HasValue)
                {
                    tenantScoped.TenantId = _currentTenantService.TenantId.Value;
                }
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
