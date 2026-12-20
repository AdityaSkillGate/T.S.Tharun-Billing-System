using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Repositories;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class SalesAndBillingTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _cashierId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public SalesAndBillingTests()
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

        var tenant = new Tenant { Id = _tenantId, Name = "TS Tharun Paints", Code = "THARUN01" };
        var branch = new Branch { Id = _branchId, TenantId = _tenantId, Name = "Sankarankovil Main Branch", BranchCode = "BR-SKL-01", State = "Tamil Nadu", StateCode = "33" };
        var category = new Category { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Paints", Code = "PNT" };
        var unit = new Unit { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Litre", Code = "LTR", AllowDecimals = true };
        var taxRate18 = new TaxRate { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "GST 18%", RatePercentage = 18.00m, CgstRate = 9.00m, SgstRate = 9.00m, IgstRate = 18.00m };

        context.Tenants.Add(tenant);
        context.Branches.Add(branch);
        context.Categories.Add(category);
        context.Units.Add(unit);
        context.TaxRates.Add(taxRate18);

        var cashier = new AdityaPos.Core.Entities.Identity.User
        {
            Id = _cashierId,
            TenantId = _tenantId,
            Username = $"cashier_{Guid.NewGuid():N}"[..12],
            Email = $"cashier_{Guid.NewGuid():N}@pos.com"[..20],
            FullName = "Tharun Cashier"
        };
        context.Users.Add(cashier);

        // Tenant Tax Setting
        context.TenantTaxSettings.Add(new TenantTaxSetting
        {
            TenantId = _tenantId,
            IsGstRegistered = true,
            GSTIN = "33AAACT1234A1Z5",
            IsTaxInclusivePricing = true,
            StateCode = "33",
            StateName = "Tamil Nadu"
        });

        // Tenant Inventory Setting
        context.TenantInventorySettings.Add(new TenantInventorySetting
        {
            TenantId = _tenantId,
            AllowNegativeStock = false
        });

        context.SaveChanges();
        return context;
    }

    private async Task<ProductVariant> CreateProductVariantAsync(AppDbContext context, decimal sellingPrice = 500m, decimal stockQty = 50m)
    {
        var category = await context.Categories.FirstAsync();
        var unit = await context.Units.FirstAsync();
        var taxRate = await context.TaxRates.FirstAsync();

        var product = new Product
        {
            TenantId = _tenantId,
            CategoryId = category.Id,
            Name = "Asian Paints Apex Ultima",
            Code = $"PRD-{Guid.NewGuid():N}"[..10],
            HsnCode = "3209"
        };
        context.Products.Add(product);
        await context.SaveChangesAsync();

        var variant = new ProductVariant
        {
            TenantId = _tenantId,
            ProductId = product.Id,
            VariantName = "1 Litre - Brilliant White",
            SKU = $"AP-APEX-{Guid.NewGuid():N}"[..12].ToUpper(),
            PrimaryBarcode = "8901234567890",
            UnitId = unit.Id,
            TaxRateId = taxRate.Id,
            PurchasePrice = 350m,
            SellingPrice = sellingPrice,
            MRP = 550m
        };
        context.ProductVariants.Add(variant);

        // Add initial branch stock
        context.BranchStocks.Add(new AdityaPos.Core.Entities.Inventory.BranchStock
        {
            TenantId = _tenantId,
            BranchId = _branchId,
            ProductVariantId = variant.Id,
            CurrentStock = stockQty,
            AllocatedStock = 0m,
            LastStockMovementAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();
        return variant;
    }

    [Fact]
    public async Task CheckoutSale_GstTaxInvoice_CalculatesTaxes_AndDecrementsBranchStock()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateProductVariantAsync(context, sellingPrice: 590m, stockQty: 20m);

        // Act: Checkout 2 units of variant (590 * 2 = 1180 with 18% inclusive GST)
        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            CustomerName = "Murugan Hardware",
            CustomerGstin = "33AAAAA1111A1Z1",
            PrimaryPaymentMethod = PaymentMethodType.UPI,
            PaidAmount = 1180m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    Quantity = 2m,
                    UnitPrice = 590m
                }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        // Assert: Financials
        Assert.NotNull(sale);
        Assert.StartsWith("INV/", sale.InvoiceNumber);
        Assert.Equal(1180m, sale.GrandTotal);
        Assert.Equal(1180m, sale.PaidAmount);
        Assert.Equal(0m, sale.BalanceDue);
        Assert.True(sale.TaxableAmount > 0);
        Assert.True(sale.CgstAmount > 0);
        Assert.True(sale.SgstAmount > 0);
        Assert.Equal(sale.CgstAmount, sale.SgstAmount); // 9% + 9% intra-state split

        // Assert: Physical BranchStock decremented by 2 (20 - 2 = 18)
        var stock = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branchId && s.ProductVariantId == variant.Id);
        Assert.NotNull(stock);
        Assert.Equal(18m, stock.CurrentStock);

        // Assert: Immutable StockTransaction audit ledger
        var tx = await context.StockTransactions
            .FirstOrDefaultAsync(t => t.ReferenceDocument == sale.InvoiceNumber);
        Assert.NotNull(tx);
        Assert.Equal(StockTransactionType.SaleGst, tx.TransactionType);
        Assert.Equal(2m, tx.QuantityOut);
        Assert.Equal(18m, tx.BalanceAfter);
    }

    [Fact]
    public async Task CheckoutSale_NonGstRetailBill_ReducesSamePhysicalInventory()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateProductVariantAsync(context, sellingPrice: 300m, stockQty: 15m);

        // Act: Non-GST Cash Memo sale of 3 units
        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.NonGstRetailBill,
            CustomerName = "Walk-in Cash Customer",
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 900m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    Quantity = 3m,
                    UnitPrice = 300m
                }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        // Assert: Mode B Cash Memo has no GST breakdown
        Assert.StartsWith("MEMO/", sale.InvoiceNumber);
        Assert.Equal(900m, sale.GrandTotal);
        Assert.Equal(0m, sale.TotalTaxAmount);

        // Assert: Inventory decremented from 15 to 12
        var stock = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branchId && s.ProductVariantId == variant.Id);
        Assert.NotNull(stock);
        Assert.Equal(12m, stock.CurrentStock);

        var tx = await context.StockTransactions
            .FirstOrDefaultAsync(t => t.ReferenceDocument == sale.InvoiceNumber);
        Assert.NotNull(tx);
        Assert.Equal(StockTransactionType.SaleNonGst, tx.TransactionType);
        Assert.Equal(3m, tx.QuantityOut);
        Assert.Equal(12m, tx.BalanceAfter);
    }

    [Fact]
    public async Task CheckoutSale_WhenNegativeStockDisabled_ShouldRejectOverselling()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateProductVariantAsync(context, stockQty: 4m);

        // Act & Assert: Attempt to bill 10 units when only 4 available must throw
        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 10m, UnitPrice = 500m }
            }
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            saleService.CheckoutSaleAsync(request, _cashierId));

        Assert.Contains("Insufficient stock", ex.Message);
    }

    [Fact]
    public async Task CheckoutSale_SplitPayments_ShouldRecordAllPaymentMethods()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateProductVariantAsync(context, sellingPrice: 1000m, stockQty: 10m);

        // Act: 1 unit @ 1000 paid as 400 Cash + 600 UPI
        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 1000m }
            },
            Payments = new List<SalePaymentRequest>
            {
                new() { PaymentMethod = PaymentMethodType.Cash, Amount = 400m },
                new() { PaymentMethod = PaymentMethodType.UPI, Amount = 600m, ReferenceNumber = "UPI-TXN-12345" }
            }
        };

        var sale = await saleService.CheckoutSaleAsync(request, _cashierId);

        Assert.Equal(1000m, sale.GrandTotal);
        Assert.Equal(1000m, sale.PaidAmount);
        Assert.Equal(2, sale.Payments.Count);
        Assert.Contains(sale.Payments, p => p.PaymentMethod == PaymentMethodType.Cash && p.Amount == 400m);
        Assert.Contains(sale.Payments, p => p.PaymentMethod == PaymentMethodType.UPI && p.Amount == 600m);
    }

    [Fact]
    public async Task HoldAndResumeSale_ShouldSavePendingBillWithoutDeductingStock()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateProductVariantAsync(context, stockQty: 25m);

        // Act: Hold a bill of 5 units
        var request = new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerName = "Held Customer",
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 5m, UnitPrice = 450m }
            }
        };

        var heldSale = await saleService.HoldSaleAsync(request, _cashierId);

        // Assert: Bill saved as Held
        Assert.Equal(SaleStatus.Held, heldSale.Status);
        Assert.StartsWith("HELD-", heldSale.InvoiceNumber);

        // Stock must NOT be deducted while on hold
        var stock = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branchId && s.ProductVariantId == variant.Id);
        Assert.Equal(25m, stock!.CurrentStock);

        // Held sales listing
        var heldList = await saleService.GetHeldSalesAsync(_branchId);
        Assert.Single(heldList);
        Assert.Equal(heldSale.Id, heldList.First().Id);

        // Act 2: Discard / resume held bill
        var deleted = await saleService.DeleteHeldSaleAsync(heldSale.Id);
        Assert.True(deleted);

        var heldListAfter = await saleService.GetHeldSalesAsync(_branchId);
        Assert.Empty(heldListAfter);
    }

    [Fact]
    public async Task CancelSale_ShouldRecreditInventory_AndMarkInvoiceCancelled()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateProductVariantAsync(context, sellingPrice: 500m, stockQty: 30m);

        // Complete sale of 5 units (stock drops to 25)
        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchId,
            DocumentType = DocumentType.GstTaxInvoice,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 5m, UnitPrice = 500m }
            }
        }, _cashierId);

        var stockAfterSale = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branchId && s.ProductVariantId == variant.Id);
        Assert.Equal(25m, stockAfterSale!.CurrentStock);

        // Act: Cancel the sale
        var cancelled = await saleService.CancelSaleAsync(sale.Id, "Cashier entered wrong customer details", _cashierId);

        // Assert
        Assert.Equal(SaleStatus.Cancelled, cancelled.Status);
        Assert.Equal("Cashier entered wrong customer details", cancelled.CancellationReason);

        // Stock restored back to 30
        var stockAfterCancel = await context.BranchStocks
            .FirstOrDefaultAsync(s => s.BranchId == _branchId && s.ProductVariantId == variant.Id);
        Assert.Equal(30m, stockAfterCancel!.CurrentStock);

        // Audit ledger contains CustomerReturn reversal entry
        var reversalTx = await context.StockTransactions
            .Where(t => t.ReferenceDocument == sale.InvoiceNumber && t.TransactionType == StockTransactionType.CustomerReturn)
            .FirstOrDefaultAsync();

        Assert.NotNull(reversalTx);
        Assert.Equal(5m, reversalTx.QuantityIn);
        Assert.Equal(30m, reversalTx.BalanceAfter);
    }

    [Fact]
    public async Task CreditSale_ShouldIncreaseCustomerOutstandingBalance()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var customer = await saleService.CreateCustomerAsync(new CreateCustomerRequest
        {
            Name = "Kannan Contractor",
            Phone = "9988776655",
            CreditLimit = 50000m
        });

        var variant = await CreateProductVariantAsync(context, sellingPrice: 2000m, stockQty: 10m);

        // Act: Bill 2000 on credit with 0 paid upfront
        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 2000m }
            }
        }, _cashierId);

        // Assert
        Assert.Equal(2000m, sale.BalanceDue);

        var updatedCustomer = await saleService.GetCustomerByIdAsync(customer.Id);
        Assert.Equal(2000m, updatedCustomer.OutstandingBalance);
    }

    [Fact]
    public async Task ProcessReturn_PartialItemReturn_RestoresInventory_TracksReturnedQuantities_AndRejectsOverReturn()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateProductVariantAsync(context, sellingPrice: 500m, stockQty: 20m);
        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerName = "Murugan Builders",
            CustomerPhone = "9876543210",
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 4m, UnitPrice = 500m }
            }
        }, _cashierId);

        var retResult = await saleService.ProcessReturnOrExchangeAsync(new CreateSalesReturnRequest
        {
            BranchId = _branchId,
            OriginalSaleId = sale.Id,
            SettlementType = SalesReturnSettlementType.Refund,
            RefundPaymentMethod = PaymentMethodType.UPI,
            PaymentReference = "UTR-REF-9001",
            PaymentDetails = "Refunded via GPay to 9876543210",
            Reason = "Excess quantity unused",
            Items = new List<SalesReturnItemRequest>
            {
                new() { SaleItemId = sale.Items[0].Id, ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 500m }
            }
        }, _cashierId);

        Assert.Equal(SalesReturnSettlementType.Refund, retResult.SettlementType);
        Assert.Equal(500m, retResult.RefundAmount);
        Assert.Equal(500m, retResult.NetSettlementAmount);
        Assert.Equal(ReturnSettlementDirection.RefundToCustomer, retResult.SettlementDirection);
        Assert.Equal("UTR-REF-9001", retResult.PaymentReference);
        Assert.Equal("Refunded via GPay to 9876543210", retResult.PaymentDetails);

        var stockAfter = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchId && s.ProductVariantId == variant.Id);
        Assert.Equal(17m, stockAfter.CurrentStock);

        var updatedSale = await saleService.GetSaleByIdAsync(sale.Id);
        Assert.Equal(SaleStatus.PartiallyRefunded, updatedSale.Status);
        Assert.Equal(500m, updatedSale.ReturnedAmount);
        Assert.Equal(1500m, updatedSale.NetActiveTotal);
        Assert.Equal(1m, updatedSale.Items[0].ReturnedQuantity);
        Assert.Equal(3m, updatedSale.Items[0].RemainingReturnableQuantity);

        await Assert.ThrowsAsync<InvalidOperationException>(() => saleService.ProcessReturnOrExchangeAsync(new CreateSalesReturnRequest
        {
            BranchId = _branchId,
            OriginalSaleId = sale.Id,
            Items = new List<SalesReturnItemRequest>
            {
                new() { SaleItemId = sale.Items[0].Id, ProductVariantId = variant.Id, Quantity = 4m, UnitPrice = 500m }
            }
        }, _cashierId));
    }

    [Fact]
    public async Task ProcessExchange_UpgradeWithUpiDifference_RestocksReturned_DeductsReplacement_AndRecordsPaymentDetails()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var returnedVar = await CreateProductVariantAsync(context, sellingPrice: 400m, stockQty: 10m);
        var replacementVar = await CreateProductVariantAsync(context, sellingPrice: 750m, stockQty: 10m);

        var origSale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerName = "Siva Construction",
            CustomerPhone = "9123456789",
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = returnedVar.Id, Quantity = 1m, UnitPrice = 400m }
            }
        }, _cashierId);

        var exResult = await saleService.ProcessReturnOrExchangeAsync(new CreateSalesReturnRequest
        {
            BranchId = _branchId,
            OriginalSaleId = origSale.Id,
            SettlementType = SalesReturnSettlementType.Exchange,
            RefundPaymentMethod = PaymentMethodType.UPI,
            PaymentReference = "UTR-EXCH-7788",
            PaymentDetails = "Customer upgraded item and paid diff via PhonePe",
            Reason = "Upgraded grade",
            Items = new List<SalesReturnItemRequest>
            {
                new() { SaleItemId = origSale.Items[0].Id, ProductVariantId = returnedVar.Id, Quantity = 1m, UnitPrice = 400m }
            },
            ExchangeItems = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = replacementVar.Id, Quantity = 1m, UnitPrice = 750m }
            }
        }, _cashierId);

        Assert.Equal(SalesReturnSettlementType.Exchange, exResult.SettlementType);
        Assert.Equal(ReturnSettlementDirection.CollectFromCustomer, exResult.SettlementDirection);
        Assert.Equal(400m, exResult.RefundAmount);
        Assert.Equal(750m, exResult.ExchangeAmount);
        Assert.Equal(350m, exResult.NetSettlementAmount);
        Assert.NotNull(exResult.ExchangeSaleId);
        Assert.NotNull(exResult.ExchangeSale);
        Assert.Equal(750m, exResult.ExchangeSale!.GrandTotal);
        Assert.Equal(750m, exResult.ExchangeSale.PaidAmount);
        Assert.Equal(0m, exResult.ExchangeSale.BalanceDue);

        var returnedStock = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchId && s.ProductVariantId == returnedVar.Id);
        var replacementStock = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchId && s.ProductVariantId == replacementVar.Id);
        Assert.Equal(10m, returnedStock.CurrentStock);
        Assert.Equal(9m, replacementStock.CurrentStock);

        var origAfter = await saleService.GetSaleByIdAsync(origSale.Id);
        Assert.Equal(SaleStatus.Refunded, origAfter.Status);
        Assert.Equal(0m, origAfter.NetActiveTotal);
    }

    [Fact]
    public async Task ProcessExchange_DowngradeExcessRefund_RefundsDifferenceAndReconcilesExchangeInvoice()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var expensiveVar = await CreateProductVariantAsync(context, sellingPrice: 900m, stockQty: 8m);
        var cheaperVar = await CreateProductVariantAsync(context, sellingPrice: 500m, stockQty: 8m);

        var origSale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerName = "Arun Traders",
            CustomerPhone = "9000112233",
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = expensiveVar.Id, Quantity = 1m, UnitPrice = 900m }
            }
        }, _cashierId);

        var exResult = await saleService.ProcessReturnOrExchangeAsync(new CreateSalesReturnRequest
        {
            BranchId = _branchId,
            OriginalSaleId = origSale.Id,
            SettlementType = SalesReturnSettlementType.Exchange,
            RefundPaymentMethod = PaymentMethodType.Cash,
            PaymentDetails = "Cash refund of Rs.400 difference",
            Reason = "Customer switched to smaller tin",
            Items = new List<SalesReturnItemRequest>
            {
                new() { SaleItemId = origSale.Items[0].Id, ProductVariantId = expensiveVar.Id, Quantity = 1m, UnitPrice = 900m }
            },
            ExchangeItems = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = cheaperVar.Id, Quantity = 1m, UnitPrice = 500m }
            }
        }, _cashierId);

        Assert.Equal(ReturnSettlementDirection.RefundToCustomer, exResult.SettlementDirection);
        Assert.Equal(900m, exResult.RefundAmount);
        Assert.Equal(500m, exResult.ExchangeAmount);
        Assert.Equal(400m, exResult.NetSettlementAmount);
        Assert.Equal(500m, exResult.ExchangeSale!.PaidAmount);
        Assert.Equal(0m, exResult.ExchangeSale.BalanceDue);
    }

    [Fact]
    public async Task GetSalesReturns_FiltersByInvoiceNumberPhoneAndCustomerName()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateProductVariantAsync(context, sellingPrice: 300m, stockQty: 15m);
        var sale1 = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerName = "Raja Painters",
            CustomerPhone = "9443322110",
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 300m } }
        }, _cashierId);

        var sale2 = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerName = "Vel Electricals",
            CustomerPhone = "9888777666",
            Items = new List<CheckoutSaleItemRequest> { new() { ProductVariantId = variant.Id, Quantity = 2m, UnitPrice = 300m } }
        }, _cashierId);

        await saleService.ProcessReturnOrExchangeAsync(new CreateSalesReturnRequest
        {
            BranchId = _branchId,
            OriginalSaleId = sale1.Id,
            Items = new List<SalesReturnItemRequest> { new() { SaleItemId = sale1.Items[0].Id, ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 300m } }
        }, _cashierId);

        await saleService.ProcessReturnOrExchangeAsync(new CreateSalesReturnRequest
        {
            BranchId = _branchId,
            OriginalSaleId = sale2.Id,
            Items = new List<SalesReturnItemRequest> { new() { SaleItemId = sale2.Items[0].Id, ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 300m } }
        }, _cashierId);

        var byPhone = await saleService.GetSalesReturnsAsync(null, _branchId, null, null, null, "9443322110", _cashierId);
        Assert.Single(byPhone);
        Assert.Equal("Raja Painters", byPhone[0].CustomerName);

        var byInv = await saleService.GetSalesReturnsAsync(null, _branchId, null, null, null, sale2.InvoiceNumber, _cashierId);
        Assert.Single(byInv);
        Assert.Equal("Vel Electricals", byInv[0].CustomerName);
    }

    [Fact]
    public async Task UpdateSale_ModifiesItemsStockCustomerAndDeliveryAddress_WhilePreservingInvoiceNumber()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant1 = await CreateProductVariantAsync(context, sellingPrice: 500m, stockQty: 20m);
        var variant2 = await CreateProductVariantAsync(context, sellingPrice: 300m, stockQty: 15m);

        var customer = await saleService.CreateCustomerAsync(new CreateCustomerRequest
        {
            Name = "Senthil Traders",
            Phone = "9876543210",
            Address = "12 Bazaar Street, Sankarankovil"
        });

        // Initial credit bill: 2 units of variant1 = 1000
        var created = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            CustomerName = "Senthil Traders",
            CustomerPhone = "9876543210",
            CustomerBillingAddress = "12 Bazaar Street, Sankarankovil",
            CustomerDeliveryAddress = "Site A, Rajapalayam",
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant1.Id, Quantity = 2m, UnitPrice = 500m }
            },
            Payments = new List<SalePaymentRequest>
            {
                new() { PaymentMethod = PaymentMethodType.Credit, Amount = 0m }
            }
        }, _cashierId);

        Assert.Equal(1000m, created.GrandTotal);
        Assert.Equal("Site A, Rajapalayam", created.CustomerDeliveryAddress);

        // Edit the completed bill: change variant1 qty 2 -> 1 (500) and add variant2 qty 2 (600) = 1100
        // Leave CustomerDeliveryAddress empty to verify auto-fallback to BillingAddress
        var updated = await saleService.UpdateSaleAsync(created.Id, new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerId = customer.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            CustomerName = "Senthil Traders",
            CustomerPhone = "9876543210",
            CustomerBillingAddress = "12 Bazaar Street, Sankarankovil",
            CustomerDeliveryAddress = "",
            PrimaryPaymentMethod = PaymentMethodType.Credit,
            PaidAmount = 0m,
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant1.Id, Quantity = 1m, UnitPrice = 500m },
                new() { ProductVariantId = variant2.Id, Quantity = 2m, UnitPrice = 300m }
            },
            Payments = new List<SalePaymentRequest>
            {
                new() { PaymentMethod = PaymentMethodType.Credit, Amount = 0m }
            }
        }, _cashierId);

        Assert.Equal(created.Id, updated.Id);
        Assert.Equal(created.InvoiceNumber, updated.InvoiceNumber);
        Assert.Equal(1100m, updated.GrandTotal);
        Assert.Equal(2, updated.Items.Count);
        Assert.Equal("12 Bazaar Street, Sankarankovil", updated.CustomerDeliveryAddress);

        var stock1 = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchId && s.ProductVariantId == variant1.Id);
        var stock2 = await context.BranchStocks.FirstAsync(s => s.BranchId == _branchId && s.ProductVariantId == variant2.Id);
        Assert.Equal(19m, stock1.CurrentStock);
        Assert.Equal(13m, stock2.CurrentStock);

        var refreshedCustomer = await context.Customers.FirstAsync(c => c.Id == customer.Id);
        Assert.Equal(1100m, refreshedCustomer.OutstandingBalance);

        var editAudit = await context.AuditLogs.FirstOrDefaultAsync(a => a.Action == "UPDATE_SALE" && a.EntityId == created.Id.ToString());
        Assert.NotNull(editAudit);
    }

    [Fact]
    public async Task CheckoutSale_UsesMainBranchCompanyAddress_AndFallsBackDeliveryAddressWhenEmpty()
    {
        using var context = CreateDbContext();
        var company = new Company
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            LegalName = "T.S. Tharun Paints",
            TradeName = "T.S. Tharun Paints",
            GSTIN = "33EXLPS0720R2ZV",
            AddressLine1 = "823/3, Main Head Office Road",
            City = "Sankarankovil",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "627756"
        };
        var subBranch = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = company.Id,
            Name = "Valliyoor Dispatch Branch",
            BranchCode = "TSTP-VLG",
            AddressLine1 = "45 Bypass Road",
            City = "Valliyoor",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "627117",
            IsMainBranch = false,
            IsActive = true
        };
        context.Companies.Add(company);
        context.Branches.Add(subBranch);
        await context.SaveChangesAsync();

        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);
        var variant = await CreateProductVariantAsync(context, sellingPrice: 500m, stockQty: 20m);
        context.BranchStocks.Add(new AdityaPos.Core.Entities.Inventory.BranchStock
        {
            TenantId = _tenantId,
            BranchId = subBranch.Id,
            ProductVariantId = variant.Id,
            CurrentStock = 10m
        });
        await context.SaveChangesAsync();

        var sale = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = subBranch.Id,
            DocumentType = DocumentType.GstTaxInvoice,
            CustomerName = "Kovai Builders",
            CustomerBillingAddress = "99 Anna Salai, Madurai",
            CustomerDeliveryAddress = "   ",
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 1m, UnitPrice = 500m }
            }
        }, _cashierId);

        Assert.Contains("823/3, Main Head Office Road", sale.CompanyAddress);
        Assert.Equal("45 Bypass Road", sale.BranchAddress);
        Assert.Equal("Valliyoor Dispatch Branch", sale.BranchName);
        Assert.Equal("99 Anna Salai, Madurai", sale.CustomerDeliveryAddress);
    }

    [Fact]
    public async Task CreateCustomer_CentralizedDuplicateDetection_AndAutoDeliveryAddressFallback()
    {
        using var context = CreateDbContext();
        var repo = new CustomerRepository(context);
        var uow = new UnitOfWork(context);
        var customerService = new CustomerService(repo, uow, _tenantService, context);

        var created = await customerService.CreateCustomerAsync(new CreateCustomerRequest
        {
            CompanyId = null,
            Name = "Murugan Hardware",
            Phone = "9944556677",
            BillingAddress = "18 Market Street, Tirunelveli",
            DeliveryAddress = ""
        });

        Assert.Null(created.CompanyId);
        Assert.Equal("18 Market Street, Tirunelveli", created.DeliveryAddress);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            customerService.CreateCustomerAsync(new CreateCustomerRequest
            {
                CompanyId = null,
                Name = "Duplicate Hardware",
                Phone = "9944556677",
                BillingAddress = "Other Address"
            }));

        Assert.Contains("already exists", ex.Message);
    }

    [Fact]
    public async Task CheckoutAndUpdateSale_WithEWayBillVehicleAndRupeeDiscounts_PersistsAccurately()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);
        var variant = await CreateProductVariantAsync(context, sellingPrice: 500m, stockQty: 20m);

        var created = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerName = "Lakshmi Constructions",
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 850m,
            BillDiscountPercentage = 0m,
            BillDiscountAmount = 50m,
            EWayBillNumber = "331009988776",
            VehicleDetails = "TN-76-AB-4321 (Tempo)",
            Items = new List<CheckoutSaleItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    Quantity = 2m,
                    UnitPrice = 500m,
                    DiscountPercentage = 0m,
                    DiscountAmount = 100m
                }
            }
        }, _cashierId);

        Assert.Equal("331009988776", created.EWayBillNumber);
        Assert.Equal("TN-76-AB-4321 (Tempo)", created.VehicleDetails);
        Assert.Equal(850m, created.GrandTotal);
        Assert.Equal(100m, created.Items.First().DiscountAmount);
        Assert.Equal(50m, created.BillDiscountAmount);

        var updated = await saleService.UpdateSaleAsync(created.Id, new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerName = "Lakshmi Constructions",
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.UPI,
            PaidAmount = 850m,
            BillDiscountPercentage = 0m,
            BillDiscountAmount = 50m,
            EWayBillNumber = "331009988999",
            VehicleDetails = "TN-76-CD-9999",
            Items = new List<CheckoutSaleItemRequest>
            {
                new()
                {
                    ProductVariantId = variant.Id,
                    Quantity = 2m,
                    UnitPrice = 500m,
                    DiscountPercentage = 0m,
                    DiscountAmount = 100m
                }
            }
        }, _cashierId);

        Assert.Equal("331009988999", updated.EWayBillNumber);
        Assert.Equal("TN-76-CD-9999", updated.VehicleDetails);
    }

    [Fact]
    public async Task CheckoutAndUpdateSale_GstTaxInvoice_WithZeroCollectedAmount_PreservesFullGstAndBalanceDue()
    {
        using var context = CreateDbContext();
        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        var variant = await CreateProductVariantAsync(context, sellingPrice: 250m, stockQty: 100m);
        var customer = new Customer
        {
            TenantId = _tenantId,
            Name = "Regular Delivery Customer",
            Phone = "9876543210",
            CreditLimit = 50000m,
            CreditDays = 30
        };
        context.Customers.Add(customer);
        await context.SaveChangesAsync();

        // Act 1: Cash mode with explicit 0 collected payment (goods dispatched first, delivery boy collects later)
        var created = await saleService.CheckoutSaleAsync(new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerId = customer.Id,
            CustomerName = customer.Name,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 0m,
            Payments = new List<SalePaymentRequest>
            {
                new() { PaymentMethod = PaymentMethodType.Cash, Amount = 0m }
            },
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 25m, UnitPrice = 250m }
            }
        }, _cashierId);

        Assert.Equal(6250m, created.GrandTotal);
        Assert.Equal(0m, created.PaidAmount);
        Assert.Equal(6250m, created.BalanceDue);
        Assert.Equal(5296.61m, created.TaxableAmount);
        Assert.Equal(476.70m, created.CgstAmount);
        Assert.Equal(476.69m, created.SgstAmount);
        Assert.Equal(953.39m, created.TotalTaxAmount);

        var fetched = await saleService.GetSaleByIdAsync(created.Id);
        Assert.Equal(953.39m, fetched.TotalTaxAmount);
        Assert.Equal(18m, fetched.Items.First().TaxRatePercentage);

        // Act 2: Edit/Update bill still with 0 collected amount
        var updated = await saleService.UpdateSaleAsync(created.Id, new CheckoutSaleRequest
        {
            BranchId = _branchId,
            CustomerId = customer.Id,
            CustomerName = customer.Name,
            DocumentType = DocumentType.GstTaxInvoice,
            PrimaryPaymentMethod = PaymentMethodType.Cash,
            PaidAmount = 0m,
            Payments = new List<SalePaymentRequest>
            {
                new() { PaymentMethod = PaymentMethodType.Cash, Amount = 0m }
            },
            Items = new List<CheckoutSaleItemRequest>
            {
                new() { ProductVariantId = variant.Id, Quantity = 25m, UnitPrice = 250m }
            }
        }, _cashierId);

        Assert.Equal(created.InvoiceNumber, updated.InvoiceNumber);
        Assert.Equal(0m, updated.PaidAmount);
        Assert.Equal(6250m, updated.BalanceDue);
        Assert.Equal(5296.61m, updated.TaxableAmount);
        Assert.Equal(953.39m, updated.TotalTaxAmount);
        Assert.Equal(9m, updated.Items.First().CgstPercentage);
        Assert.Equal(9m, updated.Items.First().SgstPercentage);

        // Assert Customer Khata AR balance equals unpaid invoice total
        var updatedCustomer = await context.Customers.FirstAsync(c => c.Id == customer.Id);
        Assert.Equal(6250m, updatedCustomer.OutstandingBalance);
    }
}
