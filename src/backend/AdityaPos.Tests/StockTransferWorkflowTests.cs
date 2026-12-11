using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class StockTransferWorkflowTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _companyAId = Guid.NewGuid(); // T.S. Tharun Paints
    private readonly Guid _companyBId = Guid.NewGuid(); // UniTech Construction Chemicals
    private readonly Guid _branchA1Id = Guid.NewGuid(); // T.S. Tharun Paints - Sankarankovil
    private readonly Guid _branchA2Id = Guid.NewGuid(); // T.S. Tharun Paints - Vennilingapuram
    private readonly Guid _branchB1Id = Guid.NewGuid(); // UniTech - Madurai Head Office
    private readonly MockTenantService _tenantService;

    public StockTransferWorkflowTests()
    {
        _tenantService = new MockTenantService { TenantId = _tenantId };
    }

    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new AppDbContext(options, _tenantService);

        var tenant = new Tenant { Id = _tenantId, Name = "Test Proprietor Tenant", Code = "PROPRIETOR" };

        var companyA = new Company
        {
            Id = _companyAId,
            TenantId = _tenantId,
            LegalName = "T.S. Tharun Paints",
            TradeName = "T.S. Tharun Paints",
            GSTIN = "33EXLPS0720R1ZW",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var companyB = new Company
        {
            Id = _companyBId,
            TenantId = _tenantId,
            LegalName = "UniTech Construction Chemicals",
            TradeName = "UniTech Construction Chemicals",
            GSTIN = "33EXLPS0720R2ZV",
            State = "Tamil Nadu",
            StateCode = "33"
        };

        var branchA1 = new Branch
        {
            Id = _branchA1Id,
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchCode = "TSTP-SKL",
            Name = "T.S. Tharun Paints – Sankarankovil",
            AddressLine1 = "823/3, Thiruvenkadam Road",
            City = "Sankarankovil",
            Pincode = "627756",
            Phone = "9750507565"
        };

        var branchA2 = new Branch
        {
            Id = _branchA2Id,
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchCode = "TSTP-VLG",
            Name = "T.S. Tharun Paints – Vennilingapuram",
            AddressLine1 = "43/2, Nethaji Street",
            City = "Vennilingapuram",
            Pincode = "627865",
            Phone = "9487857565"
        };

        var branchB1 = new Branch
        {
            Id = _branchB1Id,
            TenantId = _tenantId,
            CompanyId = _companyBId,
            BranchCode = "UT-MDU",
            Name = "UniTech – Madurai Head Office",
            AddressLine1 = "Plot No. 84, Maahin Manzil",
            City = "Madurai",
            Pincode = "625020",
            Phone = "9750507565"
        };

        var category = new Category { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Paints", Code = "CAT-PNT" };
        var brand = new Brand { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Asian Paints", Code = "BRD-AP" };
        var unit = new Unit { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Litre", Code = "LTR" };

        context.Tenants.Add(tenant);
        context.Companies.AddRange(companyA, companyB);
        context.Branches.AddRange(branchA1, branchA2, branchB1);
        context.Categories.Add(category);
        context.Brands.Add(brand);
        context.Units.Add(unit);
        context.SaveChanges();

        return context;
    }

    private async Task<ProductVariant> CreateSampleProductVariantAsync(AppDbContext context, decimal purchasePrice = 450m)
    {
        var category = await context.Categories.FirstAsync();
        var brand = await context.Brands.FirstAsync();
        var unit = await context.Units.FirstAsync();

        var product = new Product
        {
            TenantId = _tenantId,
            CategoryId = category.Id,
            BrandId = brand.Id,
            Name = "Apex Ultima Weatherproof Emulsion",
            Code = "PRD-APEX-ULT",
            HsnCode = "3209"
        };
        context.Products.Add(product);
        await context.SaveChangesAsync();

        var variant = new ProductVariant
        {
            TenantId = _tenantId,
            ProductId = product.Id,
            VariantName = "4 Litre - White",
            SKU = $"APEX-4L-{Guid.NewGuid():N}"[..18],
            UnitId = unit.Id,
            PurchasePrice = purchasePrice,
            SellingPrice = 600m,
            MRP = 650m
        };
        context.ProductVariants.Add(variant);
        await context.SaveChangesAsync();

        return variant;
    }

    [Fact]
    public async Task Lifecycle_SameCompany_Draft_Request_Approve_Dispatch_Receive_Succeeds()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        // Step 1: Seed initial stock at Source Branch (Branch A1) = 50 units
        await inventoryService.StockInAsync(_branchA1Id, variant.Id, 50m, StockTransactionType.OpeningStock, "DOC-INIT", null, "Initial stock");

        // Step 2: Create Draft Transfer from Branch A1 to Branch A2
        var transfer = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branchA1Id,
            DestinationBranchId = _branchA2Id,
            Notes = "Inter-branch transfer for store restocking",
            Items = new List<StockTransferItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 20m }
            }
        }, null);

        Assert.Equal(StockTransferStatus.Draft, transfer.Status);
        Assert.Equal(TransferType.SameCompany, transfer.TransferType);
        Assert.StartsWith("TRF-", transfer.TransferNumber);
        Assert.StartsWith("DC-", transfer.DeliveryChallanNumber);
        Assert.False(transfer.HasDiscrepancy);

        // Step 3: Request Approval
        var requested = await inventoryService.RequestStockTransferAsync(transfer.Id, null);
        Assert.Equal(StockTransferStatus.Requested, requested.Status);
        Assert.NotNull(requested.RequestedAt);

        // Step 4: Approve Transfer
        var approved = await inventoryService.ApproveStockTransferAsync(transfer.Id, null);
        Assert.Equal(StockTransferStatus.Approved, approved.Status);
        Assert.NotNull(approved.ApprovedAt);

        // Step 5: Dispatch Transfer (Stock leaves source branch and enters In-Transit)
        var dispatched = await inventoryService.DispatchStockTransferAsync(transfer.Id, new DispatchStockTransferRequest
        {
            VehicleNumber = "TN 76 AB 1234",
            TransportMode = "Company Truck",
            DriverName = "Muthu",
            DriverPhone = "9876543210"
        }, null);

        Assert.Equal(StockTransferStatus.Dispatched, dispatched.Status);
        Assert.Equal("TN 76 AB 1234", dispatched.VehicleNumber);
        Assert.Equal(20m, dispatched.TotalQuantityDispatched);
        Assert.Equal(20m, dispatched.TotalQuantityInTransit);

        // Verify Source Branch stock reduced from 50 to 30
        var sourceStock = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchA1Id && s.ProductVariantId == variant.Id);
        Assert.NotNull(sourceStock);
        Assert.Equal(30m, sourceStock.CurrentStock);

        // Verify Destination Branch stock has NOT received goods yet (still 0)
        var destStockPreReceive = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchA2Id && s.ProductVariantId == variant.Id);
        Assert.True(destStockPreReceive == null || destStockPreReceive.CurrentStock == 0m);

        // Step 6: Receive Transfer at Destination Branch
        var received = await inventoryService.ReceiveStockTransferAsync(transfer.Id, new ReceiveStockTransferRequest
        {
            Items = new List<ReceiveStockTransferItemRequest>
            {
                new() { ProductVariantId = variant.Id, ReceivedQuantity = 20m, DamagedQuantity = 0m, MissingQuantity = 0m }
            }
        }, null);

        Assert.Equal(StockTransferStatus.Received, received.Status);
        Assert.Equal(0m, received.TotalQuantityInTransit);
        Assert.Equal(20m, received.TotalQuantityReceived);
        Assert.False(received.HasDiscrepancy);

        // Verify Destination Branch stock is now 20
        var destStockPostReceive = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchA2Id && s.ProductVariantId == variant.Id);
        Assert.NotNull(destStockPostReceive);
        Assert.Equal(20m, destStockPostReceive.CurrentStock);
    }

    [Fact]
    public async Task InTransit_Invariant_Dispatched_Equals_Received_Plus_InTransit_Plus_Damaged_Plus_Missing()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        await inventoryService.StockInAsync(_branchA1Id, variant.Id, 100m, StockTransactionType.OpeningStock, "INIT", null, "Seed");

        var transfer = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branchA1Id,
            DestinationBranchId = _branchA2Id,
            Items = new List<StockTransferItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 40m }
            }
        }, null);

        await inventoryService.DispatchStockTransferAsync(transfer.Id, null);

        // Invariant after dispatch
        var t1 = await inventoryService.GetStockTransferByIdAsync(transfer.Id);
        Assert.Equal(40m, t1.TotalQuantityDispatched);
        Assert.Equal(0m, t1.TotalQuantityReceived);
        Assert.Equal(40m, t1.TotalQuantityInTransit);
        Assert.Equal(0m, t1.TotalQuantityDiscrepancy);

        // Invariant check: Dispatched = Received (0) + InTransit (40) + Discrepancy (0)
        Assert.Equal(t1.TotalQuantityDispatched, t1.TotalQuantityReceived + t1.TotalQuantityInTransit + t1.TotalQuantityDiscrepancy);

        // Partial Receipt: Receive 25 good, 3 damaged, 2 missing (remaining in transit = 10)
        var partial = await inventoryService.ReceiveStockTransferAsync(transfer.Id, new ReceiveStockTransferRequest
        {
            Items = new List<ReceiveStockTransferItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    ReceivedQuantity = 25m,
                    DamagedQuantity = 3m,
                    MissingQuantity = 2m,
                    DiscrepancyReason = DiscrepancyReason.DamagedInTransit,
                    DiscrepancyNotes = "3 cans dented and leaking; 2 cans short-shipped"
                }
            }
        }, null);

        Assert.Equal(StockTransferStatus.PartiallyReceived, partial.Status);
        Assert.Equal(40m, partial.TotalQuantityDispatched);
        Assert.Equal(25m, partial.TotalQuantityReceived);
        Assert.Equal(10m, partial.TotalQuantityInTransit);
        Assert.Equal(5m, partial.TotalQuantityDiscrepancy);
        Assert.True(partial.HasDiscrepancy);

        // Invariant check: Dispatched (40) = Received (25) + InTransit (10) + Discrepancy (5)
        Assert.Equal(partial.TotalQuantityDispatched, partial.TotalQuantityReceived + partial.TotalQuantityInTransit + partial.TotalQuantityDiscrepancy);

        // Receive remainder 10 in good condition
        var final = await inventoryService.ReceiveStockTransferAsync(transfer.Id, new ReceiveStockTransferRequest
        {
            Items = new List<ReceiveStockTransferItemRequest>
            {
                new() { ProductVariantId = variant.Id, ReceivedQuantity = 10m, DamagedQuantity = 0m, MissingQuantity = 0m }
            }
        }, null);

        Assert.Equal(StockTransferStatus.ClosedWithDiscrepancy, final.Status);
        Assert.Equal(0m, final.TotalQuantityInTransit);
        Assert.Equal(35m, final.TotalQuantityReceived);
        Assert.Equal(5m, final.TotalQuantityDiscrepancy);

        // Destination stock has ONLY accepted 35 good condition units
        var destStock = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchA2Id && s.ProductVariantId == variant.Id);
        Assert.Equal(35m, destStock!.CurrentStock);
    }

    [Fact]
    public async Task Discrepancy_Resolution_WriteOff_And_Recovery_Workflows()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context, purchasePrice: 500m);

        await inventoryService.StockInAsync(_branchA1Id, variant.Id, 20m, StockTransactionType.OpeningStock, "INIT", null, "Seed");

        var transfer = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branchA1Id,
            DestinationBranchId = _branchA2Id,
            Items = new List<StockTransferItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 10m } }
        }, null);

        await inventoryService.DispatchStockTransferAsync(transfer.Id, null);

        // Receive with 2 missing
        await inventoryService.ReceiveStockTransferAsync(transfer.Id, new ReceiveStockTransferRequest
        {
            Items = new List<ReceiveStockTransferItemRequest>
            {
                new() { ProductVariantId = variant.Id, ReceivedQuantity = 8m, MissingQuantity = 2m, DiscrepancyReason = DiscrepancyReason.MissingInTransit }
            }
        }, null);

        var discrepancyReport = await inventoryService.GetTransferDiscrepancyReportAsync();
        Assert.Single(discrepancyReport);
        Assert.Equal(2m, discrepancyReport[0].QuantityMissing);
        Assert.Equal(1000m, discrepancyReport[0].DiscrepancyLossValue); // 2 * 500 = 1000

        // Resolve discrepancy by WriteOffAsLoss
        var resolved = await inventoryService.ResolveTransferDiscrepancyAsync(transfer.Id, new ResolveTransferDiscrepancyRequest
        {
            Action = DiscrepancyResolutionAction.WriteOffAsLoss,
            ResolutionNotes = "Driver investigation completed. 2 units lost during unloading; loss approved by proprietor."
        }, null);

        Assert.Equal(DiscrepancyStatus.WrittenOff, resolved.DiscrepancyStatus);
        Assert.Contains("loss approved", resolved.DiscrepancyResolutionNotes);
    }

    [Fact]
    public async Task Cancel_After_Dispatch_Reverses_InTransit_Stock_Back_To_Source()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        await inventoryService.StockInAsync(_branchA1Id, variant.Id, 30m, StockTransactionType.OpeningStock, "INIT", null, "Seed");

        var transfer = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branchA1Id,
            DestinationBranchId = _branchA2Id,
            Items = new List<StockTransferItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 15m } }
        }, null);

        await inventoryService.DispatchStockTransferAsync(transfer.Id, null);

        // Source stock is 15 (decremented from 30)
        var sourceStockAfterDispatch = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchA1Id && s.ProductVariantId == variant.Id);
        Assert.Equal(15m, sourceStockAfterDispatch!.CurrentStock);

        // Cancel transfer while in transit (e.g. transport cancelled, vehicle recalled)
        var cancelled = await inventoryService.CancelStockTransferAsync(transfer.Id, "Delivery vehicle breakdown; goods returned to warehouse", null);
        Assert.Equal(StockTransferStatus.Cancelled, cancelled.Status);
        Assert.Equal(0m, cancelled.TotalQuantityInTransit);

        // Verify source stock restored back to 30 via TransferDispatchReversal
        var sourceStockAfterCancel = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchA1Id && s.ProductVariantId == variant.Id);
        Assert.Equal(30m, sourceStockAfterCancel!.CurrentStock);

        // Verify audit transaction in stock ledger
        var ledger = await inventoryService.GetStockLedgerAsync(_branchA1Id, variant.Id, null, null, StockTransactionType.TransferDispatchReversal);
        Assert.Single(ledger);
        Assert.Equal(15m, ledger[0].QuantityIn);
    }

    [Fact]
    public async Task InterCompany_Transfer_Is_Flagged_And_Statutory_Posting_Is_Blocked()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        await inventoryService.StockInAsync(_branchA1Id, variant.Id, 25m, StockTransactionType.OpeningStock, "INIT", null, "Seed");

        // Transfer from Branch A1 (T.S. Tharun Paints - GSTIN 33EXLPS0720R1ZW) to Branch B1 (UniTech - GSTIN 33EXLPS0720R2ZV)
        var transfer = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branchA1Id,
            DestinationBranchId = _branchB1Id,
            Notes = "Transfer of waterproofing chemical to UniTech Madurai",
            Items = new List<StockTransferItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 10m } }
        }, null);

        // Assert Inter-Company classification
        Assert.Equal(TransferType.InterCompany, transfer.TransferType);
        Assert.False(transfer.IsInterCompanyStatutoryPosted);
        Assert.NotNull(transfer.InterCompanyBlockReason);
        Assert.Contains("GST accountant", transfer.InterCompanyBlockReason);

        // Dispatch transfer
        var dispatched = await inventoryService.DispatchStockTransferAsync(transfer.Id, null);
        Assert.Equal(StockTransferStatus.Dispatched, dispatched.Status);
        Assert.False(dispatched.IsInterCompanyStatutoryPosted);

        // Get Rule 55 Delivery Challan Document
        var doc = await inventoryService.GetStockTransferDocumentAsync(transfer.Id);
        Assert.Equal(TransferType.InterCompany, doc.TransferType);
        Assert.Contains("Rule 55", doc.RuleReference);
        Assert.Contains("CROSS-GSTIN TRANSFER", doc.StatutoryWarning);
        Assert.Equal("33EXLPS0720R1ZW", doc.SenderGSTIN);
        Assert.Equal("33EXLPS0720R2ZV", doc.RecipientGSTIN);
    }

    [Fact]
    public async Task Insufficient_Stock_Throws_Exception_On_Approval()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        // Source branch only has 5 units
        await inventoryService.StockInAsync(_branchA1Id, variant.Id, 5m, StockTransactionType.OpeningStock, "INIT", null, "Seed");

        // Request 50 units
        var transfer = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branchA1Id,
            DestinationBranchId = _branchA2Id,
            Items = new List<StockTransferItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 50m } }
        }, null);

        // Approval must fail due to insufficient stock
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            inventoryService.ApproveStockTransferAsync(transfer.Id, null));

        Assert.Contains("Insufficient stock", ex.Message);
    }

    [Fact]
    public async Task Cancel_Before_Dispatch_Leaves_Stock_Untouched()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        await inventoryService.StockInAsync(_branchA1Id, variant.Id, 25m, StockTransactionType.OpeningStock, "INIT", null, "Seed");

        var transfer = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branchA1Id,
            DestinationBranchId = _branchA2Id,
            Items = new List<StockTransferItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 10m } }
        }, null);

        await inventoryService.RequestStockTransferAsync(transfer.Id, null);
        await inventoryService.ApproveStockTransferAsync(transfer.Id, null);

        // Cancel before dispatch
        var cancelled = await inventoryService.CancelStockTransferAsync(transfer.Id, "Order modified by client", null);
        Assert.Equal(StockTransferStatus.Cancelled, cancelled.Status);
        Assert.Equal("Order modified by client", cancelled.CancellationReason);

        // Source branch stock remains 25 (untouched)
        var sourceStock = await context.BranchStocks.FirstOrDefaultAsync(s => s.BranchId == _branchA1Id && s.ProductVariantId == variant.Id);
        Assert.Equal(25m, sourceStock!.CurrentStock);
    }

    [Fact]
    public async Task Double_Dispatch_Throws_InvalidOperationException()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        await inventoryService.StockInAsync(_branchA1Id, variant.Id, 25m, StockTransactionType.OpeningStock, "INIT", null, "Seed");

        var transfer = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branchA1Id,
            DestinationBranchId = _branchA2Id,
            Items = new List<StockTransferItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 10m } }
        }, null);

        await inventoryService.DispatchStockTransferAsync(transfer.Id, null);

        // Attempting to dispatch again must throw
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            inventoryService.DispatchStockTransferAsync(transfer.Id, null));
    }

    [Fact]
    public async Task InTransit_Report_Filters_By_Branch_And_Company()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        await inventoryService.StockInAsync(_branchA1Id, variant.Id, 100m, StockTransactionType.OpeningStock, "INIT", null, "Seed");

        var transfer1 = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branchA1Id,
            DestinationBranchId = _branchA2Id,
            Items = new List<StockTransferItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 15m } }
        }, null);

        var transfer2 = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branchA1Id,
            DestinationBranchId = _branchB1Id,
            Items = new List<StockTransferItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 25m } }
        }, null);

        await inventoryService.DispatchStockTransferAsync(transfer1.Id, null);
        await inventoryService.DispatchStockTransferAsync(transfer2.Id, null);

        var allInTransit = await inventoryService.GetInTransitReportAsync();
        Assert.Equal(2, allInTransit.Count);

        var branchA2Report = await inventoryService.GetInTransitReportAsync(branchId: _branchA2Id);
        Assert.Single(branchA2Report);
        Assert.Equal(15m, branchA2Report[0].QuantityInTransit);

        var branchB1Report = await inventoryService.GetInTransitReportAsync(branchId: _branchB1Id);
        Assert.Single(branchB1Report);
        Assert.Equal(25m, branchB1Report[0].QuantityInTransit);
        Assert.Equal(TransferType.InterCompany, branchB1Report[0].TransferType);
    }
}
