using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Accounting;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AdityaPos.Tests;

public class EstimateWorkflowTests
{
    private sealed class EstimateFixture
    {
        public Guid TenantId { get; } = Guid.NewGuid();
        public Guid CompanyTharunId { get; } = Guid.NewGuid();
        public Guid CompanyUniTechId { get; } = Guid.NewGuid();

        public Guid BranchTstpSklId { get; } = Guid.NewGuid();
        public Guid BranchTstpVlgId { get; } = Guid.NewGuid();
        public Guid BranchUtMduId { get; } = Guid.NewGuid();
        public Guid BranchUtTnvId { get; } = Guid.NewGuid();
        public Guid BranchUtSklId { get; } = Guid.NewGuid();

        public Guid OwnerUserId { get; } = Guid.NewGuid();
        public Guid CashierSklId { get; } = Guid.NewGuid();
        public Guid CashierUtMduId { get; } = Guid.NewGuid();

        public MockTenantService TenantService { get; }
        public AppDbContext Context { get; }
        public InventoryService InventoryService { get; }
        public SaleService SaleService { get; }
        public CompanyBranchAuthorizationService AuthService { get; }
        public EstimateService EstimateService { get; }
        public GstReportingService GstReportingService { get; }

        public ProductVariant PaintVariant { get; private set; } = null!;
        public ProductVariant EpoxyVariant { get; private set; } = null!;

        public EstimateFixture(string dbName)
        {
            TenantService = new MockTenantService { TenantId = TenantId };
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            Context = new AppDbContext(options, TenantService);
            Seed();

            InventoryService = new InventoryService(Context, TenantService);
            SaleService = new SaleService(Context, TenantService, InventoryService);
            AuthService = new CompanyBranchAuthorizationService(Context, TenantService);
            EstimateService = new EstimateService(Context, TenantService, AuthService, SaleService);
            GstReportingService = new GstReportingService(Context, TenantService);
        }

        private void Seed()
        {
            var tenant = new Tenant { Id = TenantId, Name = "Tharun & UniTech ERP", Code = "ADITYA" };
            var compTharun = new Company
            {
                Id = CompanyTharunId,
                TenantId = TenantId,
                LegalName = "T.S. Tharun Paints",
                TradeName = "T.S. Tharun Paints",
                GSTIN = "33EXLPS0720R1ZW",
                State = "Tamil Nadu",
                StateCode = "33",
                AddressLine1 = "823/3 Thiruvenkadam Road, Sankarankovil"
            };
            var compUniTech = new Company
            {
                Id = CompanyUniTechId,
                TenantId = TenantId,
                LegalName = "UniTech Construction Chemicals",
                TradeName = "UniTech Construction Chemicals",
                GSTIN = "33EXLPS0720R2ZV",
                State = "Tamil Nadu",
                StateCode = "33",
                AddressLine1 = "Madurai Depot"
            };

            var b1 = new Branch { Id = BranchTstpSklId, TenantId = TenantId, CompanyId = CompanyTharunId, BranchCode = "TSTP-SKL", Name = "Tharun Sankarankovil", State = "Tamil Nadu", StateCode = "33" };
            var b2 = new Branch { Id = BranchTstpVlgId, TenantId = TenantId, CompanyId = CompanyTharunId, BranchCode = "TSTP-VLG", Name = "Tharun Vilathikulam", State = "Tamil Nadu", StateCode = "33" };
            var b3 = new Branch { Id = BranchUtMduId, TenantId = TenantId, CompanyId = CompanyUniTechId, BranchCode = "UT-MDU", Name = "UniTech Madurai", State = "Tamil Nadu", StateCode = "33" };
            var b4 = new Branch { Id = BranchUtTnvId, TenantId = TenantId, CompanyId = CompanyUniTechId, BranchCode = "UT-TNV", Name = "UniTech Tirunelveli", State = "Tamil Nadu", StateCode = "33" };
            var b5 = new Branch { Id = BranchUtSklId, TenantId = TenantId, CompanyId = CompanyUniTechId, BranchCode = "UT-SKL", Name = "UniTech Sankarankovil", State = "Tamil Nadu", StateCode = "33" };

            var ownerRole = new Role { Id = Guid.NewGuid(), TenantId = TenantId, Name = "Tenant Owner" };
            var cashierRole = new Role { Id = Guid.NewGuid(), TenantId = TenantId, Name = "Cashier" };
            var billingPerm = new Permission { Id = Guid.NewGuid(), Code = "pos.billing", Description = "POS Billing", Category = "Sales" };
            var viewReportsPerm = new Permission { Id = Guid.NewGuid(), Code = "reports.view", Description = "Reports View", Category = "Reports" };
            var exportReportsPerm = new Permission { Id = Guid.NewGuid(), Code = "reports.export", Description = "Reports Export", Category = "Reports" };

            var owner = new User { Id = OwnerUserId, TenantId = TenantId, Username = "owner", Email = "owner@tst.in", FullName = "Proprietor", IsActive = true };
            var cashier1 = new User { Id = CashierSklId, TenantId = TenantId, Username = "cashier_skl", Email = "c1@tst.in", FullName = "SKL Cashier", IsActive = true };
            var cashier2 = new User { Id = CashierUtMduId, TenantId = TenantId, Username = "cashier_ut", Email = "c2@ut.in", FullName = "UT MDU Cashier", IsActive = true };

            var unit = new Unit { Id = Guid.NewGuid(), TenantId = TenantId, Name = "Bucket", Symbol = "BKT" };
            var category = new Category { Id = Guid.NewGuid(), TenantId = TenantId, Name = "Exterior Paints" };
            var tax18 = new TaxRate { Id = Guid.NewGuid(), TenantId = TenantId, Name = "GST 18%", RatePercentage = 18m };
            var tax28 = new TaxRate { Id = Guid.NewGuid(), TenantId = TenantId, Name = "GST 28%", RatePercentage = 28m };

            var paintProd = new Product { Id = Guid.NewGuid(), TenantId = TenantId, Name = "Berger WeatherCoat", Code = "BWC-20", HsnCode = "3208", CategoryId = category.Id, IsActive = true };
            PaintVariant = new ProductVariant { Id = Guid.NewGuid(), TenantId = TenantId, ProductId = paintProd.Id, VariantName = "20L Bucket", SKU = "BWC-20L", SellingPrice = 4720m, PurchasePrice = 3400m, UnitId = unit.Id, TaxRateId = tax18.Id, IsActive = true };

            var epoxyProd = new Product { Id = Guid.NewGuid(), TenantId = TenantId, Name = "MYK Laticrete Epoxy", Code = "MYK-EPX", HsnCode = "3214", CategoryId = category.Id, IsActive = true };
            EpoxyVariant = new ProductVariant { Id = Guid.NewGuid(), TenantId = TenantId, ProductId = epoxyProd.Id, VariantName = "5Kg Pack", SKU = "MYK-5KG", SellingPrice = 1180m, PurchasePrice = 800m, UnitId = unit.Id, TaxRateId = tax28.Id, IsActive = true };

            Context.Tenants.Add(tenant);
            Context.Companies.AddRange(compTharun, compUniTech);
            Context.Branches.AddRange(b1, b2, b3, b4, b5);
            Context.Permissions.AddRange(billingPerm, viewReportsPerm, exportReportsPerm);
            Context.Roles.AddRange(ownerRole, cashierRole);
            Context.RolePermissions.AddRange(
                new RolePermission { RoleId = cashierRole.Id, PermissionId = billingPerm.Id },
                new RolePermission { RoleId = cashierRole.Id, PermissionId = viewReportsPerm.Id });
            Context.Users.AddRange(owner, cashier1, cashier2);
            Context.UserRoles.AddRange(
                new UserRole { UserId = OwnerUserId, RoleId = ownerRole.Id },
                new UserRole { UserId = CashierSklId, RoleId = cashierRole.Id },
                new UserRole { UserId = CashierUtMduId, RoleId = cashierRole.Id });

            Context.UserBranchAccesses.AddRange(
                new UserBranchAccess { UserId = OwnerUserId, BranchId = BranchTstpSklId, IsDefault = true },
                new UserBranchAccess { UserId = OwnerUserId, BranchId = BranchTstpVlgId },
                new UserBranchAccess { UserId = OwnerUserId, BranchId = BranchUtMduId },
                new UserBranchAccess { UserId = OwnerUserId, BranchId = BranchUtTnvId },
                new UserBranchAccess { UserId = OwnerUserId, BranchId = BranchUtSklId },
                new UserBranchAccess { UserId = CashierSklId, BranchId = BranchTstpSklId, IsDefault = true },
                new UserBranchAccess { UserId = CashierUtMduId, BranchId = BranchUtMduId, IsDefault = true });

            Context.Units.Add(unit);
            Context.Categories.Add(category);
            Context.TaxRates.AddRange(tax18, tax28);
            Context.Products.AddRange(paintProd, epoxyProd);
            Context.ProductVariants.AddRange(PaintVariant, EpoxyVariant);

            foreach (var b in new[] { b1, b2, b3, b4, b5 })
            {
                Context.BranchStocks.AddRange(
                    new BranchStock { TenantId = TenantId, BranchId = b.Id, CompanyId = b.CompanyId, ProductId = paintProd.Id, ProductVariantId = PaintVariant.Id, CurrentStock = 50m, MinStockLevel = 5m },
                    new BranchStock { TenantId = TenantId, BranchId = b.Id, CompanyId = b.CompanyId, ProductId = epoxyProd.Id, ProductVariantId = EpoxyVariant.Id, CurrentStock = 50m, MinStockLevel = 5m });
            }

            Context.TenantTaxSettings.Add(new TenantTaxSetting
            {
                TenantId = TenantId,
                IsGstRegistered = true,
                GSTIN = "33EXLPS0720R1ZW",
                IsTaxInclusivePricing = true,
                StateCode = "33",
                StateName = "Tamil Nadu"
            });

            Context.TenantInventorySettings.Add(new TenantInventorySetting
            {
                TenantId = TenantId,
                AllowNegativeStock = false
            });

            Context.SaveChanges();
        }

        public CreateOrUpdateEstimateRequest BuildSampleRequest(Guid branchId, Guid? customerId = null, string? customerState = "Tamil Nadu", string? customerGstin = null) => new()
        {
            BranchId = branchId,
            CustomerId = customerId,
            EstimateDate = new DateTime(2026, 6, 15, 10, 0, 0, DateTimeKind.Utc),
            ValidUntil = DateTime.UtcNow.AddDays(15),
            TaxMode = DocumentType.GstTaxInvoice,
            CustomerName = customerId.HasValue ? "Contractor" : "Walk-in Contractor",
            CustomerPhone = "9876543210",
            CustomerState = customerState,
            CustomerGstin = customerGstin,
            Items = new List<EstimateItemRequest>
            {
                new() { ProductVariantId = PaintVariant.Id, Quantity = 2m, UnitPrice = PaintVariant.SellingPrice }
            }
        };
    }

    [Fact]
    public async Task Case01_CreateDraftEstimate_AssignsEstimateNumber_AndDoesNotTouchStockArOrGl()
    {
        var fx = new EstimateFixture(nameof(Case01_CreateDraftEstimate_AssignsEstimateNumber_AndDoesNotTouchStockArOrGl));
        var created = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);

        Assert.Equal("EST-TSTP-SKL-26-27-0001", created.EstimateNumber);
        Assert.Equal(EstimateStatus.Draft, created.Status);
        Assert.Equal(9440m, created.GrandTotal);
        Assert.Equal(0, await fx.Context.Sales.CountAsync());
        Assert.Equal(0, await fx.Context.StockTransactions.CountAsync());
        Assert.Equal(0, await fx.Context.CustomerReceivableLedgers.CountAsync());
        Assert.Equal(0, await fx.Context.JournalEntries.CountAsync());
        var stock = await fx.Context.BranchStocks.FirstAsync(bs => bs.BranchId == fx.BranchTstpSklId && bs.ProductVariantId == fx.PaintVariant.Id);
        Assert.Equal(50m, stock.CurrentStock);
    }

    [Fact]
    public async Task Case02_EditDraftEstimate_UpdatesLinesAndTotals_WhileLeavingFinancialsUntouched()
    {
        var fx = new EstimateFixture(nameof(Case02_EditDraftEstimate_UpdatesLinesAndTotals_WhileLeavingFinancialsUntouched));
        var created = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);

        var updateReq = fx.BuildSampleRequest(fx.BranchTstpSklId);
        updateReq.Items = new List<EstimateItemRequest>
        {
            new() { ProductVariantId = fx.PaintVariant.Id, Quantity = 3m, UnitPrice = fx.PaintVariant.SellingPrice }
        };

        var updated = await fx.EstimateService.UpdateDraftEstimateAsync(created.Id, updateReq, fx.OwnerUserId);
        Assert.Equal(created.EstimateNumber, updated.EstimateNumber);
        Assert.Equal(14160m, updated.GrandTotal);
        Assert.Equal(0, await fx.Context.Sales.CountAsync());
        Assert.Equal(0, await fx.Context.StockTransactions.CountAsync());
    }

    [Fact]
    public async Task Case03_MarkSent_RecordsSentSnapshotAndTimestamp()
    {
        var fx = new EstimateFixture(nameof(Case03_MarkSent_RecordsSentSnapshotAndTimestamp));
        var created = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchUtMduId), fx.OwnerUserId);

        var sent = await fx.EstimateService.MarkSentAsync(created.Id, "WhatsApp PDF shared", fx.OwnerUserId);
        Assert.Equal(EstimateStatus.Sent, sent.Status);
        Assert.NotNull(sent.SentAt);
        Assert.Equal(2, sent.StatusHistories.Count);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fx.EstimateService.UpdateDraftEstimateAsync(sent.Id, fx.BuildSampleRequest(fx.BranchUtMduId), fx.OwnerUserId));
    }

    [Fact]
    public async Task Case04_BranchNumberingIsolation_GeneratesIndependentSequencePerBranchAcrossAll5Branches()
    {
        var fx = new EstimateFixture(nameof(Case04_BranchNumberingIsolation_GeneratesIndependentSequencePerBranchAcrossAll5Branches));
        var e1 = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        var e2 = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpVlgId), fx.OwnerUserId);
        var e3 = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchUtMduId), fx.OwnerUserId);
        var e4 = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchUtTnvId), fx.OwnerUserId);
        var e5 = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchUtSklId), fx.OwnerUserId);
        var e1Second = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);

        Assert.Equal("EST-TSTP-SKL-26-27-0001", e1.EstimateNumber);
        Assert.Equal("EST-TSTP-VLG-26-27-0001", e2.EstimateNumber);
        Assert.Equal("EST-UT-MDU-26-27-0001", e3.EstimateNumber);
        Assert.Equal("EST-UT-TNV-26-27-0001", e4.EstimateNumber);
        Assert.Equal("EST-UT-SKL-26-27-0001", e5.EstimateNumber);
        Assert.Equal("EST-TSTP-SKL-26-27-0002", e1Second.EstimateNumber);

        // Confirm Tax Invoice sequence starts independently at 0001
        var sale = await fx.SaleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = fx.BranchTstpSklId,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 4720m,
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = fx.PaintVariant.Id, Quantity = 1m, UnitPrice = 4720m } }
        }, fx.OwnerUserId);
        Assert.DoesNotContain("EST-", sale.InvoiceNumber);
        Assert.EndsWith("-0001", sale.InvoiceNumber.Replace("/", "-"));
    }

    [Fact]
    public async Task Case05_ConcurrentEstimateCreation_ProducesUniqueSequentialNumbersWithoutCollisions()
    {
        var dbName = nameof(Case05_ConcurrentEstimateCreation_ProducesUniqueSequentialNumbersWithoutCollisions);
        var fxSeed = new EstimateFixture(dbName);
        var numbers = new System.Collections.Concurrent.ConcurrentBag<string>();

        var tasks = Enumerable.Range(0, 6).Select(async _ =>
        {
            var opts = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            var tenantSvc = new MockTenantService { TenantId = fxSeed.TenantId };
            await using var ctx = new AppDbContext(opts, tenantSvc);
            var inv = new InventoryService(ctx, tenantSvc);
            var sale = new SaleService(ctx, tenantSvc, inv);
            var auth = new CompanyBranchAuthorizationService(ctx, tenantSvc);
            var estSvc = new EstimateService(ctx, tenantSvc, auth, sale);
            var created = await estSvc.CreateEstimateAsync(fxSeed.BuildSampleRequest(fxSeed.BranchTstpSklId), fxSeed.OwnerUserId);
            numbers.Add(created.EstimateNumber);
        });

        await Task.WhenAll(tasks);

        Assert.Equal(6, numbers.Count);
        Assert.Equal(6, numbers.Distinct().Count());
    }

    [Fact]
    public async Task Case06_ItemLevelDiscount_CalculatesTaxAndLineTotalsAccurately()
    {
        var fx = new EstimateFixture(nameof(Case06_ItemLevelDiscount_CalculatesTaxAndLineTotalsAccurately));
        var req = fx.BuildSampleRequest(fx.BranchTstpSklId);
        req.Items = new List<EstimateItemRequest>
        {
            new() { ProductVariantId = fx.PaintVariant.Id, Quantity = 1m, UnitPrice = 4720m, DiscountPercentage = 10m }
        };

        var est = await fx.EstimateService.CreateEstimateAsync(req, fx.OwnerUserId);
        Assert.Equal(472m, est.ItemDiscountTotal);
        Assert.Equal(4248m, est.GrandTotal);
        Assert.Equal(3600m, est.TaxableAmount);
        Assert.Equal(324m, est.CgstAmount);
        Assert.Equal(324m, est.SgstAmount);
    }

    [Fact]
    public async Task Case07_OverallDiscount_ProratesAcrossLinesWithPennyReconciliation()
    {
        var fx = new EstimateFixture(nameof(Case07_OverallDiscount_ProratesAcrossLinesWithPennyReconciliation));
        var req = fx.BuildSampleRequest(fx.BranchTstpSklId);
        req.OverallDiscountPercentage = 10m;
        req.Items = new List<EstimateItemRequest>
        {
            new() { ProductVariantId = fx.PaintVariant.Id, Quantity = 1m, UnitPrice = 4720m },
            new() { ProductVariantId = fx.EpoxyVariant.Id, Quantity = 1m, UnitPrice = 1180m }
        };

        var est = await fx.EstimateService.CreateEstimateAsync(req, fx.OwnerUserId);
        Assert.Equal(5900m, est.SubTotal);
        Assert.Equal(590m, est.OverallDiscountAmount);
        Assert.Equal(5310m, est.GrandTotal);
        Assert.Equal(est.SubTotal - est.TotalDiscountAmount, est.TaxableAmount + est.TotalTaxAmount);
    }

    [Fact]
    public async Task Case08_IntraStateTamilNaduEstimate_SplitsGstEquallyIntoCgstAndSgst()
    {
        var fx = new EstimateFixture(nameof(Case08_IntraStateTamilNaduEstimate_SplitsGstEquallyIntoCgstAndSgst));
        var est = await fx.EstimateService.CreateEstimateAsync(
            fx.BuildSampleRequest(fx.BranchTstpSklId, customerState: "Tamil Nadu", customerGstin: "33ABCDE1234F1Z5"),
            fx.OwnerUserId);

        Assert.False(est.IsInterState);
        Assert.Equal(8000m, est.TaxableAmount);
        Assert.Equal(720m, est.CgstAmount);
        Assert.Equal(720m, est.SgstAmount);
        Assert.Equal(0m, est.IgstAmount);
    }

    [Fact]
    public async Task Case09_InterStateCustomerEstimate_ComputesIgstWithoutCgstOrSgst()
    {
        var fx = new EstimateFixture(nameof(Case09_InterStateCustomerEstimate_ComputesIgstWithoutCgstOrSgst));
        var est = await fx.EstimateService.CreateEstimateAsync(
            fx.BuildSampleRequest(fx.BranchUtMduId, customerState: "Kerala", customerGstin: "32ABCDE1234F1Z5"),
            fx.OwnerUserId);

        Assert.True(est.IsInterState);
        Assert.Equal(8000m, est.TaxableAmount);
        Assert.Equal(0m, est.CgstAmount);
        Assert.Equal(0m, est.SgstAmount);
        Assert.Equal(1440m, est.IgstAmount);
    }

    [Fact]
    public async Task Case10_AcceptEstimate_TransitionsToAcceptedAndLogsAuditHistory()
    {
        var fx = new EstimateFixture(nameof(Case10_AcceptEstimate_TransitionsToAcceptedAndLogsAuditHistory));
        var created = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        var sent = await fx.EstimateService.MarkSentAsync(created.Id, "Sent via email", fx.OwnerUserId);
        var accepted = await fx.EstimateService.AcceptEstimateAsync(sent.Id, "PO #101 received", fx.OwnerUserId);

        Assert.Equal(EstimateStatus.Accepted, accepted.Status);
        Assert.NotNull(accepted.AcceptedAt);
        Assert.Equal(3, accepted.StatusHistories.Count);
    }

    [Fact]
    public async Task Case11_RejectEstimate_RecordsReasonAndBlocksConversion()
    {
        var fx = new EstimateFixture(nameof(Case11_RejectEstimate_RecordsReasonAndBlocksConversion));
        var created = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        var rejected = await fx.EstimateService.RejectEstimateAsync(created.Id, "Competitor quote lower", fx.OwnerUserId);

        Assert.Equal(EstimateStatus.Rejected, rejected.Status);
        Assert.Equal("Competitor quote lower", rejected.RejectionReason);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fx.EstimateService.ConvertToInvoiceAsync(rejected.Id, new ConvertEstimateToInvoiceRequest { PaidAmount = 9440m }, fx.OwnerUserId));
    }

    [Fact]
    public async Task Case12_MarkEstimateExpired_PreventsUnconfirmedConversion()
    {
        var fx = new EstimateFixture(nameof(Case12_MarkEstimateExpired_PreventsUnconfirmedConversion));
        var req = fx.BuildSampleRequest(fx.BranchTstpSklId);
        req.ValidUntil = DateTime.UtcNow.AddDays(-2);
        var created = await fx.EstimateService.CreateEstimateAsync(req, fx.OwnerUserId);
        var accepted = await fx.EstimateService.AcceptEstimateAsync(created.Id, null, fx.OwnerUserId);

        var preview = await fx.EstimateService.GetConversionPreviewAsync(accepted.Id, fx.OwnerUserId);
        Assert.True(preview.IsExpired);
        Assert.NotEmpty(preview.Warnings);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fx.EstimateService.ConvertToInvoiceAsync(accepted.Id, new ConvertEstimateToInvoiceRequest
            {
                PrimaryPaymentMethod = PaymentMethodType.Cash,
                PaidAmount = 9440m,
                ConfirmWithWarnings = false
            }, fx.OwnerUserId));

        var converted = await fx.EstimateService.ConvertToInvoiceAsync(accepted.Id, new ConvertEstimateToInvoiceRequest
        {
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 9440m,
            ConfirmWithWarnings = true
        }, fx.OwnerUserId);
        Assert.Equal(EstimateStatus.Converted, converted.Status);
        Assert.NotNull(converted.ConvertedSaleId);
    }

    [Fact]
    public async Task Case13_ConvertAcceptedEstimateToInvoice_CreatesSaleReducesStockPostsLedgerAndLinksIds()
    {
        var fx = new EstimateFixture(nameof(Case13_ConvertAcceptedEstimateToInvoice_CreatesSaleReducesStockPostsLedgerAndLinksIds));
        var customer = new Customer
        {
            TenantId = fx.TenantId,
            CompanyId = fx.CompanyTharunId,
            Code = "CUST-100",
            Name = "Kovai Builders",
            Phone = "9842211122",
            CreditLimit = 100000m,
            CreditDays = 30,
            IsActive = true
        };
        fx.Context.Customers.Add(customer);
        await fx.Context.SaveChangesAsync();

        var est = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId, customer.Id), fx.OwnerUserId);
        await fx.EstimateService.AcceptEstimateAsync(est.Id, null, fx.OwnerUserId);

        var converted = await fx.EstimateService.ConvertToInvoiceAsync(est.Id, new ConvertEstimateToInvoiceRequest
        {
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m
        }, fx.OwnerUserId);

        Assert.Equal(EstimateStatus.Converted, converted.Status);
        Assert.NotNull(converted.ConvertedSaleId);
        Assert.NotNull(converted.ConvertedInvoiceNumber);

        var stock = await fx.Context.BranchStocks.FirstAsync(bs => bs.BranchId == fx.BranchTstpSklId && bs.ProductVariantId == fx.PaintVariant.Id);
        Assert.Equal(48m, stock.CurrentStock);

        var sale = await fx.Context.Sales.FirstAsync(s => s.Id == converted.ConvertedSaleId!.Value);
        Assert.Equal(9440m, sale.GrandTotal);
        Assert.Equal(1, await fx.Context.CustomerReceivableLedgers.CountAsync());
        Assert.Equal(1, await fx.Context.StockTransactions.CountAsync());
    }

    [Fact]
    public async Task Case14_DuplicateConversionAttempt_IsBlockedWithInvalidOperationException()
    {
        var fx = new EstimateFixture(nameof(Case14_DuplicateConversionAttempt_IsBlockedWithInvalidOperationException));
        var est = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        await fx.EstimateService.AcceptEstimateAsync(est.Id, null, fx.OwnerUserId);
        await fx.EstimateService.ConvertToInvoiceAsync(est.Id, new ConvertEstimateToInvoiceRequest
        {
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 9440m
        }, fx.OwnerUserId);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fx.EstimateService.ConvertToInvoiceAsync(est.Id, new ConvertEstimateToInvoiceRequest
            {
                PrimaryPaymentMethod = PaymentMethodType.Cash,
                PaidAmount = 9440m
            }, fx.OwnerUserId));
        Assert.Contains("already been converted", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, await fx.Context.Sales.CountAsync());
    }

    [Fact]
    public async Task Case15_UnauthorizedCashier_CannotAcceptOrConvertOrOverrideUnitRate()
    {
        var fx = new EstimateFixture(nameof(Case15_UnauthorizedCashier_CannotAcceptOrConvertOrOverrideUnitRate));

        // Cashier tries overriding catalog price -> blocked
        var overrideReq = fx.BuildSampleRequest(fx.BranchTstpSklId);
        overrideReq.Items[0].UnitPrice = 3500m;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fx.EstimateService.CreateEstimateAsync(overrideReq, fx.CashierSklId));

        // Cashier creates normal estimate at catalog rate -> allowed
        var est = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.CashierSklId);
        Assert.Equal(EstimateStatus.Draft, est.Status);

        // Cashier tries Accept or Convert without pos.discount / Manager -> blocked
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fx.EstimateService.AcceptEstimateAsync(est.Id, null, fx.CashierSklId));
        await fx.EstimateService.AcceptEstimateAsync(est.Id, "Owner approved", fx.OwnerUserId);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fx.EstimateService.ConvertToInvoiceAsync(est.Id, new ConvertEstimateToInvoiceRequest { PaidAmount = 9440m }, fx.CashierSklId));
    }

    [Fact]
    public async Task Case16_EditAfterConversion_IsBlockedToPreserveAuditTrail()
    {
        var fx = new EstimateFixture(nameof(Case16_EditAfterConversion_IsBlockedToPreserveAuditTrail));
        var est = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        await fx.EstimateService.AcceptEstimateAsync(est.Id, null, fx.OwnerUserId);
        await fx.EstimateService.ConvertToInvoiceAsync(est.Id, new ConvertEstimateToInvoiceRequest { PaidAmount = 9440m }, fx.OwnerUserId);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fx.EstimateService.UpdateDraftEstimateAsync(est.Id, fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId));
    }

    [Fact]
    public async Task Case17_ConvertWithInsufficientStock_BlockedByPreviewAndSaleCheckout()
    {
        var fx = new EstimateFixture(nameof(Case17_ConvertWithInsufficientStock_BlockedByPreviewAndSaleCheckout));
        var req = fx.BuildSampleRequest(fx.BranchTstpSklId);
        req.Items[0].Quantity = 999m;
        var est = await fx.EstimateService.CreateEstimateAsync(req, fx.OwnerUserId);
        await fx.EstimateService.AcceptEstimateAsync(est.Id, null, fx.OwnerUserId);

        var preview = await fx.EstimateService.GetConversionPreviewAsync(est.Id, fx.OwnerUserId);
        Assert.True(preview.HasInsufficientStock);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fx.EstimateService.ConvertToInvoiceAsync(est.Id, new ConvertEstimateToInvoiceRequest { PaidAmount = 1000m, ConfirmWithWarnings = true }, fx.OwnerUserId));
    }

    [Fact]
    public async Task Case18_ConvertAfterCatalogPriceOrTaxDrift_ShowsPreviewWarningsAndRespectsPriceOption()
    {
        var fx = new EstimateFixture(nameof(Case18_ConvertAfterCatalogPriceOrTaxDrift_ShowsPreviewWarningsAndRespectsPriceOption));
        var est = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        await fx.EstimateService.AcceptEstimateAsync(est.Id, null, fx.OwnerUserId);

        // Catalog selling price rises from 4720 -> 5000
        var variant = await fx.Context.ProductVariants.FirstAsync(v => v.Id == fx.PaintVariant.Id);
        variant.SellingPrice = 5000m;
        await fx.Context.SaveChangesAsync();

        var preview = await fx.EstimateService.GetConversionPreviewAsync(est.Id, fx.OwnerUserId);
        Assert.True(preview.HasPriceChanges);
        Assert.Equal(9440m, preview.EstimateGrandTotal);
        Assert.Equal(10000m, preview.CurrentPricesGrandTotal);

        var converted = await fx.EstimateService.ConvertToInvoiceAsync(est.Id, new ConvertEstimateToInvoiceRequest
        {
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 10000m,
            ConfirmWithWarnings = true,
            UseCurrentCatalogPrices = true
        }, fx.OwnerUserId);

        var sale = await fx.Context.Sales.FirstAsync(s => s.Id == converted.ConvertedSaleId!.Value);
        Assert.Equal(10000m, sale.GrandTotal);
    }

    [Fact]
    public async Task Case19_NonConvertedEstimates_NeverAppearInGstSalesRegisterOrImpactRevenue()
    {
        var fx = new EstimateFixture(nameof(Case19_NonConvertedEstimates_NeverAppearInGstSalesRegisterOrImpactRevenue));
        var d1 = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        var d2 = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        await fx.EstimateService.MarkSentAsync(d2.Id, null, fx.OwnerUserId);
        var d3 = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        await fx.EstimateService.AcceptEstimateAsync(d3.Id, null, fx.OwnerUserId);
        var d4 = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        await fx.EstimateService.RejectEstimateAsync(d4.Id, "Not needed", fx.OwnerUserId);

        var salesRegister = await fx.GstReportingService.GetSalesGstRegisterAsync(new GstSalesRegisterFilterRequest
        {
            CompanyId = fx.CompanyTharunId,
            FromDate = DateTime.UtcNow.AddYears(-1),
            ToDate = DateTime.UtcNow.AddYears(1)
        });

        Assert.Equal(0, salesRegister.TotalInvoicesCount);
        Assert.Equal(0m, salesRegister.TotalInvoiceValue);
        Assert.Equal(0, await fx.Context.Sales.CountAsync());
        Assert.Equal(4, (await fx.EstimateService.GetEstimatesAsync(fx.CompanyTharunId, null, null, null, null, null, null, null, 1, 20, null, null, fx.OwnerUserId)).TotalCount);
    }

    [Fact]
    public async Task Case20_CrossCompanyIsolation_ReportsAndExports_EnforceCompanyAndBranchBoundaries()
    {
        var fx = new EstimateFixture(nameof(Case20_CrossCompanyIsolation_ReportsAndExports_EnforceCompanyAndBranchBoundaries));

        // UniTech Customer assigned to Tharun Paints branch estimate -> blocked
        var utCustomer = new Customer
        {
            TenantId = fx.TenantId,
            CompanyId = fx.CompanyUniTechId,
            Code = "UT-C1",
            Name = "UniTech Builder",
            Phone = "9842100001",
            IsActive = true
        };
        fx.Context.Customers.Add(utCustomer);
        await fx.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId, utCustomer.Id), fx.OwnerUserId));

        // Create estimates in both companies
        var tharunEst = await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchTstpSklId), fx.OwnerUserId);
        await fx.EstimateService.CreateEstimateAsync(fx.BuildSampleRequest(fx.BranchUtMduId, utCustomer.Id), fx.OwnerUserId);

        // UniTech cashier cannot view Tharun Paints estimate
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fx.EstimateService.GetEstimateByIdAsync(tharunEst.Id, fx.CashierUtMduId));

        // All 7 Reports & Exports (CSV + XLSX)
        var reports = await fx.EstimateService.GetEstimateReportsAsync(null, null, null, null, 15, fx.OwnerUserId);
        Assert.Equal(2, reports.Register.Count);
        Assert.Equal(2, reports.ByBranch.Count);
        Assert.True(reports.ByStatus.Count >= 6);
        Assert.Equal(2, reports.PendingFollowUp.Count);

        var csvBytes = await fx.EstimateService.ExportEstimatesReportAsync(null, null, null, null, "csv", fx.OwnerUserId);
        Assert.Contains("Estimate Number", System.Text.Encoding.UTF8.GetString(csvBytes));

        var xlsxBytes = await fx.EstimateService.ExportEstimatesReportAsync(null, null, null, null, "xlsx", fx.OwnerUserId);
        Assert.True(xlsxBytes.Length > 100);
        // PK zip signature for .xlsx
        Assert.Equal((byte)'P', xlsxBytes[0]);
        Assert.Equal((byte)'K', xlsxBytes[1]);
    }
}
