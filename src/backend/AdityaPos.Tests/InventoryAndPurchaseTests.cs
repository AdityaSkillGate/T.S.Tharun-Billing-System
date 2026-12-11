using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class InventoryAndPurchaseTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branch1Id = Guid.NewGuid();
    private readonly Guid _branch2Id = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public InventoryAndPurchaseTests()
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

        // Seed basic tenant, branches, and sample product
        var tenant = new Tenant { Id = _tenantId, Name = "Test Tenant", Code = "TENANT01" };
        var branch1 = new Branch { Id = _branch1Id, TenantId = _tenantId, Name = "Main Branch", BranchCode = "BR-01" };
        var branch2 = new Branch { Id = _branch2Id, TenantId = _tenantId, Name = "West Branch", BranchCode = "BR-02" };
        var category = new Category { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Paints", Code = "CAT-PNT" };
        var brand = new Brand { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Asian Paints", Code = "BRD-AP" };
        var unit = new Unit { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Litre", Code = "LTR" };

        context.Tenants.Add(tenant);
        context.Branches.AddRange(branch1, branch2);
        context.Categories.Add(category);
        context.Brands.Add(brand);
        context.Units.Add(unit);
        context.SaveChanges();

        return context;
    }

    private async Task<ProductVariant> CreateSampleProductVariantAsync(AppDbContext context, string sku = "AP-ROY-1L", decimal reorderLevel = 10m)
    {
        var product = new Product
        {
            TenantId = _tenantId,
            CategoryId = (await context.Categories.FirstAsync()).Id,
            Name = "Royale Luxury Emulsion",
            Code = $"PRD-{Guid.NewGuid():N}"[..10]
        };
        context.Products.Add(product);
        await context.SaveChangesAsync();

        var variant = new ProductVariant
        {
            TenantId = _tenantId,
            ProductId = product.Id,
            VariantName = "1 Litre White",
            SKU = sku,
            UnitId = (await context.Units.FirstAsync()).Id,
            PurchasePrice = 300m,
            SellingPrice = 450m,
            MRP = 490m,
            ReorderLevel = reorderLevel
        };
        context.ProductVariants.Add(variant);
        await context.SaveChangesAsync();

        return variant;
    }

    [Fact]
    public async Task StockIn_ShouldIncreaseCurrentStock_AndRecordAuditLedger()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        // Act: Stock In 25 units
        var stock = await inventoryService.StockInAsync(
            _branch1Id,
            variant.Id,
            25m,
            StockTransactionType.OpeningStock,
            "OPENING-001",
            null,
            "Initial opening stock");

        // Assert
        Assert.Equal(25m, stock.CurrentStock);
        Assert.Equal(25m, stock.AvailableStock);

        var ledger = await context.StockTransactions
            .Where(t => t.BranchId == _branch1Id && t.ProductVariantId == variant.Id)
            .ToListAsync();

        Assert.Single(ledger);
        var tx = ledger.First();
        Assert.Equal(StockTransactionType.OpeningStock, tx.TransactionType);
        Assert.Equal(25m, tx.QuantityIn);
        Assert.Equal(0m, tx.QuantityOut);
        Assert.Equal(25m, tx.BalanceAfter);
        Assert.Equal("OPENING-001", tx.ReferenceDocument);
    }

    [Fact]
    public async Task StockOut_WhenNegativeStockDisabled_ShouldThrowExceptionOnInsufficientStock()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        // Explicitly set AllowNegativeStock = false
        context.TenantInventorySettings.Add(new TenantInventorySetting
        {
            TenantId = _tenantId,
            AllowNegativeStock = false
        });
        await context.SaveChangesAsync();

        // Stock in 5 units
        await inventoryService.StockInAsync(_branch1Id, variant.Id, 5m, StockTransactionType.OpeningStock, "DOC1", null, "Initial");

        // Act & Assert: Attempting to stock out 10 units must throw InvalidOperationException
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            inventoryService.StockOutAsync(_branch1Id, variant.Id, 10m, StockTransactionType.SaleGst, "INV-001", null, "Sale"));

        Assert.Contains("Insufficient stock", ex.Message);
    }

    [Fact]
    public async Task StockOut_WhenNegativeStockAllowed_ShouldAllowNegativeStockAndRecordLedger()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        // Explicitly set AllowNegativeStock = true
        context.TenantInventorySettings.Add(new TenantInventorySetting
        {
            TenantId = _tenantId,
            AllowNegativeStock = true
        });
        await context.SaveChangesAsync();

        // Act: Stock out 5 units with zero initial stock
        var stock = await inventoryService.StockOutAsync(
            _branch1Id,
            variant.Id,
            5m,
            StockTransactionType.SaleNonGst,
            "MEMO-001",
            null,
            "Cash memo sale");

        // Assert
        Assert.Equal(-5m, stock.CurrentStock);

        var tx = await context.StockTransactions
            .FirstOrDefaultAsync(t => t.BranchId == _branch1Id && t.ProductVariantId == variant.Id);

        Assert.NotNull(tx);
        Assert.Equal(StockTransactionType.SaleNonGst, tx.TransactionType);
        Assert.Equal(5m, tx.QuantityOut);
        Assert.Equal(-5m, tx.BalanceAfter);
    }

    [Fact]
    public async Task PurchaseReceipt_ShouldIncreaseStock_AndIncreaseSupplierOutstandingBalance()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var purchaseService = new PurchaseService(context, _tenantService, inventoryService);
        var variant = await CreateSampleProductVariantAsync(context);

        // Create supplier
        var supplier = await purchaseService.CreateSupplierAsync(new CreateSupplierRequest
        {
            Code = "SUP-AP",
            Name = "Asian Paints Depot",
            Phone = "9876543210",
            GSTIN = "33AAACA1234A1Z5"
        });

        // Act: Create Purchase Receipt for 50 units @ 300 = 15000
        var receipt = await purchaseService.CreatePurchaseReceiptAsync(new CreatePurchaseReceiptRequest
        {
            BranchId = _branch1Id,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "DEPOT-INV-9988",
            Items = new List<PurchaseReceiptItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    ReceivedQuantity = 50m,
                    UnitCost = 300m
                }
            }
        }, null);

        // Assert
        Assert.Equal(15000m, receipt.TotalAmount);

        // Stock in branch should now be 50
        var branchStock = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branch1Id && s.ProductVariantId == variant.Id);
        Assert.NotNull(branchStock);
        Assert.Equal(50m, branchStock.CurrentStock);

        // Supplier outstanding balance should increase to 15000
        var updatedSupplier = await purchaseService.GetSupplierByIdAsync(supplier.Id);
        Assert.Equal(15000m, updatedSupplier.OutstandingBalance);

        // Ledger must show PurchaseReceipt transaction
        var tx = await context.StockTransactions
            .FirstOrDefaultAsync(t => t.ReferenceDocument == receipt.ReceiptNumber);
        Assert.NotNull(tx);
        Assert.Equal(StockTransactionType.PurchaseReceipt, tx.TransactionType);
        Assert.Equal(50m, tx.QuantityIn);
        Assert.Equal(50m, tx.BalanceAfter);
    }

    [Fact]
    public async Task SupplierReturn_ShouldDecreaseStock_AndDecreaseSupplierOutstandingBalance()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var purchaseService = new PurchaseService(context, _tenantService, inventoryService);
        var variant = await CreateSampleProductVariantAsync(context);

        var supplier = await purchaseService.CreateSupplierAsync(new CreateSupplierRequest
        {
            Code = "SUP-RET",
            Name = "Berger Paints",
            Phone = "9876543211"
        });

        // First receive 20 units
        await purchaseService.CreatePurchaseReceiptAsync(new CreatePurchaseReceiptRequest
        {
            BranchId = _branch1Id,
            SupplierId = supplier.Id,
            Items = new List<PurchaseReceiptItemRequest>
            {
                new() { ProductVariantId = variant.Id, ReceivedQuantity = 20m, UnitCost = 200m }
            }
        }, null);

        // Act: Return 5 defective units
        var returnDoc = await purchaseService.CreateSupplierReturnAsync(new CreateSupplierReturnRequest
        {
            BranchId = _branch1Id,
            SupplierId = supplier.Id,
            Reason = "Damaged packaging during transit",
            Items = new List<SupplierReturnItemRequest>
            {
                new() { ProductVariantId = variant.Id, ReturnQuantity = 5m, UnitCost = 200m }
            }
        }, null);

        // Assert
        Assert.Equal(1000m, returnDoc.TotalAmount);

        // Remaining stock should be 15
        var stock = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branch1Id && s.ProductVariantId == variant.Id);
        Assert.Equal(15m, stock!.CurrentStock);

        // Supplier balance was 4000 - 1000 = 3000
        var updatedSupplier = await purchaseService.GetSupplierByIdAsync(supplier.Id);
        Assert.Equal(3000m, updatedSupplier.OutstandingBalance);
    }

    [Fact]
    public async Task SupplierPayment_ShouldReduceOutstandingBalance()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var purchaseService = new PurchaseService(context, _tenantService, inventoryService);

        var supplier = await purchaseService.CreateSupplierAsync(new CreateSupplierRequest
        {
            Code = "SUP-PAY",
            Name = "Birla Opus Paints",
            Phone = "9876543212"
        });

        // Set outstanding balance directly
        var supEntity = await context.Suppliers.FindAsync(supplier.Id);
        supEntity!.OutstandingBalance = 10000m;
        await context.SaveChangesAsync();

        // Act: Record payment of 4000
        var payment = await purchaseService.RecordSupplierPaymentAsync(new RecordSupplierPaymentRequest
        {
            SupplierId = supplier.Id,
            Amount = 4000m,
            PaymentMethod = SupplierPaymentMethod.UPI,
            ReferenceNumber = "UPI9876543210"
        });

        // Assert
        Assert.Equal(4000m, payment.Amount);
        var updatedSupplier = await purchaseService.GetSupplierByIdAsync(supplier.Id);
        Assert.Equal(6000m, updatedSupplier.OutstandingBalance);
    }

    [Fact]
    public async Task StockTransfer_Workflow_DispatchesFromSourceAndReceivesAtDestination()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        // Initial stock in Branch 1 = 30 units
        await inventoryService.StockInAsync(_branch1Id, variant.Id, 30m, StockTransactionType.OpeningStock, "DOC-INIT", null, "Init");

        // Act 1: Create Transfer from Branch 1 to Branch 2 for 10 units
        var transfer = await inventoryService.CreateStockTransferAsync(new CreateStockTransferRequest
        {
            SourceBranchId = _branch1Id,
            DestinationBranchId = _branch2Id,
            Notes = "Urgent stock replenishment",
            Items = new List<StockTransferItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 10m }
            }
        }, null);

        Assert.Equal(StockTransferStatus.Draft, transfer.Status);

        // Act 2: Dispatch transfer (decrements Branch 1)
        var dispatched = await inventoryService.DispatchStockTransferAsync(transfer.Id, null);
        Assert.Equal(StockTransferStatus.Dispatched, dispatched.Status);

        var sourceStock = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branch1Id && s.ProductVariantId == variant.Id);
        Assert.Equal(20m, sourceStock!.CurrentStock);

        // Destination stock should still be 0 before receiving
        var destStockBefore = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branch2Id && s.ProductVariantId == variant.Id);
        Assert.True(destStockBefore == null || destStockBefore.CurrentStock == 0m);

        // Act 3: Receive transfer at Branch 2
        var received = await inventoryService.ReceiveStockTransferAsync(transfer.Id, null);
        Assert.Equal(StockTransferStatus.Received, received.Status);

        var destStockAfter = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branch2Id && s.ProductVariantId == variant.Id);
        Assert.NotNull(destStockAfter);
        Assert.Equal(10m, destStockAfter.CurrentStock);
    }

    [Fact]
    public async Task StockAdjustment_DamagedStock_ShouldReduceStockAndRecordDamagedReason()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        // Stock in 20 units
        await inventoryService.StockInAsync(_branch1Id, variant.Id, 20m, StockTransactionType.OpeningStock, "DOC-INIT", null, "Init");

        // Act: Adjust 3 damaged units
        var adj = await inventoryService.CreateStockAdjustmentAsync(new CreateStockAdjustmentRequest
        {
            BranchId = _branch1Id,
            Reason = StockAdjustmentReason.Damaged,
            Notes = "Leaking paint tin",
            Items = new List<StockAdjustmentItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    AdjustmentType = StockAdjustmentType.Decrease,
                    Quantity = 3m,
                    UnitCost = 300m
                }
            }
        }, null);

        // Assert
        var stock = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branch1Id && s.ProductVariantId == variant.Id);
        Assert.Equal(17m, stock!.CurrentStock);

        var tx = await context.StockTransactions
            .FirstOrDefaultAsync(t => t.ReferenceDocument == adj.AdjustmentNumber);
        Assert.NotNull(tx);
        Assert.Equal(StockTransactionType.DamagedStock, tx.TransactionType);
        Assert.Equal(3m, tx.QuantityOut);
        Assert.Equal(17m, tx.BalanceAfter);
    }

    [Fact]
    public async Task StockCount_Reconciliation_ShouldReconcileShortageAndSurplus()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var variant = await CreateSampleProductVariantAsync(context);

        // System stock is 10 units
        await inventoryService.StockInAsync(_branch1Id, variant.Id, 10m, StockTransactionType.OpeningStock, "INIT", null, "Init");

        // Physical count finds only 8 units (discrepancy: -2)
        var count = await inventoryService.CreateStockCountAsync(new CreateStockCountRequest
        {
            BranchId = _branch1Id,
            Items = new List<StockCountItemRequest>
            {
                new() { ProductVariantId = variant.Id, PhysicalStock = 8m }
            }
        }, null);

        Assert.Equal(-2m, count.Items.First().Discrepancy);

        // Act: Reconcile count
        var reconciled = await inventoryService.ReconcileStockCountAsync(count.Id, null);
        Assert.True(reconciled.Items.First().IsReconciled);

        // Assert: System stock now updated to 8 units
        var stock = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branch1Id && s.ProductVariantId == variant.Id);
        Assert.Equal(8m, stock!.CurrentStock);
    }

    [Fact]
    public async Task LowStockAlerts_ShouldReturnVariantsAtOrBelowThreshold()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        
        // Variant 1: Reorder level 10, current stock 3 -> LowStock
        var v1 = await CreateSampleProductVariantAsync(context, "SKU-LOW", reorderLevel: 10m);
        await inventoryService.StockInAsync(_branch1Id, v1.Id, 3m, StockTransactionType.OpeningStock, "INIT", null, "Init");

        // Variant 2: Reorder level 10, current stock 25 -> Healthy
        var v2 = await CreateSampleProductVariantAsync(context, "SKU-HEALTHY", reorderLevel: 10m);
        await inventoryService.StockInAsync(_branch1Id, v2.Id, 25m, StockTransactionType.OpeningStock, "INIT", null, "Init");

        // Act: Fetch alerts
        var alerts = await inventoryService.GetStockAlertsAsync(_branch1Id);

        // Assert
        Assert.Single(alerts);
        Assert.Equal(v1.Id, alerts.First().ProductVariantId);
        Assert.Equal(StockAlertType.LowStock, alerts.First().AlertType);
    }
}
