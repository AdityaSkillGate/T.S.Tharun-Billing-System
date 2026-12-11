using System.Text;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class ReportingService : IReportingService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;

    public ReportingService(AppDbContext context, ICurrentTenantService currentTenantService)
    {
        _context = context;
        _currentTenantService = currentTenantService;
    }

    private Guid RequireTenantId()
    {
        return _currentTenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context is required for reporting operations.");
    }

    // ==========================================
    // OWNER DASHBOARD METRICS
    // ==========================================

    public async Task<OwnerDashboardMetricsDto> GetOwnerDashboardMetricsAsync(
        Guid? branchId,
        Guid? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        List<Guid>? companyBranchIds = null;
        string? companyName = null;
        if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            var company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == companyId.Value, cancellationToken);
            companyName = company?.TradeName ?? company?.LegalName;
            companyBranchIds = await _context.Branches
                .Where(b => b.TenantId == tenantId && b.CompanyId == companyId.Value)
                .Select(b => b.Id)
                .ToListAsync(cancellationToken);
        }

        var todayUtc = DateTime.UtcNow.Date;
        var yesterdayUtc = todayUtc.AddDays(-1);
        var monthStartUtc = new DateTime(todayUtc.Year, todayUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        // Date-windowed query: Only fetch completed sales within active analytical window (month / 7-day trend / yesterday)
        var earliestDate = monthStartUtc < todayUtc.AddDays(-6) ? monthStartUtc : todayUtc.AddDays(-6);
        if (yesterdayUtc < earliestDate) earliestDate = yesterdayUtc;

        var salesQuery = _context.Sales
            .AsNoTracking()
            .Include(s => s.Items)
            .Where(s => s.Status == SaleStatus.Completed && s.InvoiceDate >= earliestDate);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            salesQuery = salesQuery.Where(s => s.CompanyId == companyId.Value || (companyBranchIds != null && companyBranchIds.Contains(s.BranchId)));
        }

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            salesQuery = salesQuery.Where(s => s.BranchId == branchId.Value);

        var completedSales = await salesQuery.ToListAsync(cancellationToken);

        var todaySalesList = completedSales.Where(s => s.InvoiceDate >= todayUtc).ToList();
        var yesterdaySalesList = completedSales.Where(s => s.InvoiceDate >= yesterdayUtc && s.InvoiceDate < todayUtc).ToList();
        var monthSalesList = completedSales.Where(s => s.InvoiceDate >= monthStartUtc).ToList();

        var todaySales = todaySalesList.Sum(s => s.GrandTotal);
        var yesterdaySales = yesterdaySalesList.Sum(s => s.GrandTotal);
        var monthSales = monthSalesList.Sum(s => s.GrandTotal);
        var todayInvoices = todaySalesList.Count;
        var monthInvoices = monthSalesList.Count;
        var todayDiscounts = todaySalesList.Sum(s => s.TotalDiscountAmount);
        var monthDiscounts = monthSalesList.Sum(s => s.TotalDiscountAmount);

        // Sales Returns
        var returnsQuery = _context.SalesReturns.AsNoTracking().AsQueryable();
        if (branchId.HasValue && branchId.Value != Guid.Empty)
            returnsQuery = returnsQuery.Where(r => r.BranchId == branchId.Value);
        else if (companyBranchIds != null)
            returnsQuery = returnsQuery.Where(r => companyBranchIds.Contains(r.BranchId));

        var todayReturns = await returnsQuery
            .Where(r => r.ReturnDate >= todayUtc)
            .SumAsync(r => r.RefundAmount, cancellationToken);

        // Purchases
        var purchaseQuery = _context.PurchaseReceipts.AsNoTracking().AsQueryable();
        if (branchId.HasValue && branchId.Value != Guid.Empty)
            purchaseQuery = purchaseQuery.Where(p => p.BranchId == branchId.Value);
        else if (companyBranchIds != null)
            purchaseQuery = purchaseQuery.Where(p => companyBranchIds.Contains(p.BranchId));

        var monthPurchases = await purchaseQuery
            .Where(p => p.ReceiptDate >= monthStartUtc)
            .SumAsync(p => p.TotalAmount, cancellationToken);

        // Gross Profit Calculation (Revenue - COGS)
        decimal monthCogs = 0m;
        foreach (var sale in monthSalesList)
        {
            foreach (var item in sale.Items)
            {
                monthCogs += item.Quantity * item.UnitCost;
            }
        }
        var monthGrossProfit = monthSales - monthCogs;
        var monthGrossMargin = monthSales > 0 ? Math.Round((monthGrossProfit / monthSales) * 100m, 2) : 0m;

        // Stock Valuation & Counts
        var branchStockQuery = _context.BranchStocks
            .AsNoTracking()
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Product!)
                    .ThenInclude(p => p.Category)
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Unit)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            branchStockQuery = branchStockQuery.Where(s => s.BranchId == branchId.Value);
        else if (companyBranchIds != null)
            branchStockQuery = branchStockQuery.Where(s => companyBranchIds.Contains(s.BranchId));

        var branchStocks = await branchStockQuery.ToListAsync(cancellationToken);

        decimal totalCostValue = 0m;
        decimal totalRetailValue = 0m;
        int lowStockCount = 0;
        int outStockCount = 0;

        foreach (var s in branchStocks)
        {
            var cost = s.ProductVariant?.PurchasePrice ?? 0m;
            var retail = s.ProductVariant?.SellingPrice ?? 0m;
            var current = s.CurrentStock;
            var minLevel = s.MinStockLevel > 0 ? s.MinStockLevel : (s.ProductVariant?.ReorderLevel ?? 5m);

            if (current > 0)
            {
                totalCostValue += current * cost;
                totalRetailValue += current * retail;
            }

            if (current <= 0)
                outStockCount++;
            else if (current <= minLevel)
                lowStockCount++;
        }

        // Outstanding Balances
        var custDue = await _context.Customers
            .AsNoTracking()
            .Where(c => c.IsActive && c.OutstandingBalance > 0)
            .SumAsync(c => c.OutstandingBalance, cancellationToken);

        var supDue = await _context.Suppliers
            .AsNoTracking()
            .Where(s => s.IsActive && s.OutstandingBalance > 0)
            .SumAsync(s => s.OutstandingBalance, cancellationToken);

        var totalActiveProducts = await _context.Products
            .AsNoTracking()
            .CountAsync(p => p.IsActive, cancellationToken);

        // Visual Stock Movement Bars (Top active variants)
        var topMovements = new List<StockMovementBarDto>();
        var sampleStocks = branchStocks.OrderByDescending(s => s.CurrentStock).Take(6).ToList();

        var variantIds = sampleStocks.Select(s => s.ProductVariantId).ToList();
        var transactions = await _context.StockTransactions
            .AsNoTracking()
            .Where(t => variantIds.Contains(t.ProductVariantId))
            .ToListAsync(cancellationToken);

        foreach (var s in sampleStocks)
        {
            var vTxs = transactions.Where(t => t.ProductVariantId == s.ProductVariantId).ToList();
            var stockIn = vTxs.Sum(t => t.QuantityIn);
            var stockOut = vTxs.Sum(t => t.QuantityOut);
            var min = s.MinStockLevel > 0 ? s.MinStockLevel : (s.ProductVariant?.ReorderLevel ?? 5m);

            string status = "Healthy";
            if (s.CurrentStock <= 0) status = "OutOfStock";
            else if (s.CurrentStock <= min) status = "LowStock";

            topMovements.Add(new StockMovementBarDto
            {
                ProductVariantId = s.ProductVariantId,
                ProductName = s.ProductVariant?.Product?.Name ?? string.Empty,
                VariantName = s.ProductVariant?.VariantName ?? string.Empty,
                SKU = s.ProductVariant?.SKU ?? string.Empty,
                UnitName = s.ProductVariant?.Unit?.Name ?? "Units",
                StockInQuantity = stockIn,
                StockOutQuantity = stockOut,
                CurrentStockQuantity = s.CurrentStock,
                ReorderLevel = min,
                Status = status
            });
        }

        // Daily Sales Trend (Last 7 Days)
        var trend = new List<DailySalesPointDto>();
        for (int i = 6; i >= 0; i--)
        {
            var d = todayUtc.AddDays(-i);
            var nextD = d.AddDays(1);
            var daySales = completedSales.Where(s => s.InvoiceDate >= d && s.InvoiceDate < nextD).ToList();
            trend.Add(new DailySalesPointDto
            {
                Date = d.ToString("yyyy-MM-dd"),
                DayName = d.ToString("ddd"),
                Revenue = daySales.Sum(s => s.GrandTotal),
                InvoicesCount = daySales.Count
            });
        }

        // Category Sales Distribution
        var catSalesMap = new Dictionary<string, (decimal revenue, decimal units)>();
        foreach (var s in monthSalesList)
        {
            foreach (var item in s.Items)
            {
                var catName = branchStocks
                    .FirstOrDefault(bs => bs.ProductVariantId == item.ProductVariantId)?
                    .ProductVariant?.Product?.Category?.Name ?? "General Retail";

                if (!catSalesMap.ContainsKey(catName))
                    catSalesMap[catName] = (0m, 0m);

                var cur = catSalesMap[catName];
                catSalesMap[catName] = (cur.revenue + item.LineTotal, cur.units + item.Quantity);
            }
        }

        var catList = catSalesMap.Select(kv => new CategorySalesDistributionDto
        {
            CategoryName = kv.Key,
            TotalRevenue = kv.Value.revenue,
            UnitsSold = kv.Value.units,
            PercentageShare = monthSales > 0 ? Math.Round((kv.Value.revenue / monthSales) * 100m, 1) : 0m
        }).OrderByDescending(c => c.TotalRevenue).Take(5).ToList();

        // Top Selling Products
        var productSalesMap = new Dictionary<Guid, (string name, string sku, decimal units, decimal rev, decimal profit)>();
        foreach (var s in monthSalesList)
        {
            foreach (var item in s.Items)
            {
                if (!productSalesMap.ContainsKey(item.ProductVariantId))
                {
                    productSalesMap[item.ProductVariantId] = (item.ProductName, item.SKU, 0m, 0m, 0m);
                }
                var p = productSalesMap[item.ProductVariantId];
                var profit = item.LineTotal - (item.Quantity * item.UnitCost);
                productSalesMap[item.ProductVariantId] = (p.name, p.sku, p.units + item.Quantity, p.rev + item.LineTotal, p.profit + profit);
            }
        }

        var topProducts = productSalesMap.Select(kv => new TopSellingProductDto
        {
            ProductVariantId = kv.Key,
            ProductName = kv.Value.name,
            SKU = kv.Value.sku,
            UnitsSold = kv.Value.units,
            TotalRevenue = kv.Value.rev,
            GrossProfit = kv.Value.profit
        }).OrderByDescending(p => p.UnitsSold).Take(5).ToList();

        // Payment Method Shares
        var paymentsQuery = _context.SalePayments
            .AsNoTracking()
            .Include(p => p.Sale)
            .Where(p => p.Sale != null && p.Sale.InvoiceDate >= monthStartUtc && p.Sale.Status == SaleStatus.Completed);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            paymentsQuery = paymentsQuery.Where(p => p.Sale!.BranchId == branchId.Value);
        else if (companyBranchIds != null)
            paymentsQuery = paymentsQuery.Where(p => p.Sale != null && ((companyId.HasValue && p.Sale.CompanyId == companyId.Value) || companyBranchIds.Contains(p.Sale.BranchId)));

        var monthPayments = await paymentsQuery.ToListAsync(cancellationToken);
        var totalPaymentsAmt = monthPayments.Sum(p => p.Amount);

        var paymentShares = monthPayments
            .GroupBy(p => p.PaymentMethod)
            .Select(g => new PaymentMethodShareDto
            {
                PaymentMethod = g.Key.ToString(),
                TotalAmount = g.Sum(p => p.Amount),
                TransactionCount = g.Count(),
                PercentageShare = totalPaymentsAmt > 0 ? Math.Round((g.Sum(p => p.Amount) / totalPaymentsAmt) * 100m, 1) : 0m
            })
            .OrderByDescending(p => p.TotalAmount)
            .ToList();

        return new OwnerDashboardMetricsDto
        {
            CompanyId = companyId,
            CompanyName = companyName,
            TodaySales = todaySales,
            YesterdaySales = yesterdaySales,
            MonthSales = monthSales,
            TodayInvoicesCount = todayInvoices,
            MonthInvoicesCount = monthInvoices,
            TodayDiscounts = todayDiscounts,
            MonthDiscounts = monthDiscounts,
            TodaySalesReturns = todayReturns,
            MonthPurchases = monthPurchases,
            MonthGrossProfit = monthGrossProfit,
            MonthGrossMarginPercentage = monthGrossMargin,
            TotalStockValueAtCost = totalCostValue,
            TotalStockValueAtRetail = totalRetailValue,
            CustomerOutstandingReceivable = custDue,
            SupplierOutstandingPayable = supDue,
            LowStockItemsCount = lowStockCount,
            OutOfStockItemsCount = outStockCount,
            TotalActiveProductsCount = totalActiveProducts,
            TopStockMovements = topMovements,
            DailySalesTrend = trend,
            CategorySales = catList,
            TopSellingProducts = topProducts,
            PaymentMethodShares = paymentShares
        };
    }

    // ==========================================
    // DETAILED SALES REPORT
    // ==========================================

    public async Task<List<SalesReportRowDto>> GetSalesReportAsync(
        SalesReportFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Payments)
            .Where(s => s.Status == SaleStatus.Completed);

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty)
            query = query.Where(s => s.CompanyId == request.CompanyId.Value || (s.Branch != null && s.Branch.CompanyId == request.CompanyId.Value));

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            query = query.Where(s => s.BranchId == request.BranchId.Value);

        if (request.FromDate.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(request.FromDate.Value.Date, DateTimeKind.Utc);
            query = query.Where(s => s.InvoiceDate >= fromUtc);
        }

        if (request.ToDate.HasValue)
        {
            var endOfDay = DateTime.SpecifyKind(request.ToDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
            query = query.Where(s => s.InvoiceDate <= endOfDay);
        }

        if (request.DocumentType.HasValue)
            query = query.Where(s => (int)s.DocumentType == request.DocumentType.Value);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim().ToLower();
            query = query.Where(x =>
                x.InvoiceNumber.ToLower().Contains(s) ||
                x.CustomerName.ToLower().Contains(s));
        }

        var sales = await query
            .OrderByDescending(s => s.InvoiceDate)
            .Take(500)
            .ToListAsync(cancellationToken);

        return sales.Select(s => new SalesReportRowDto
        {
            SaleId = s.Id,
            InvoiceNumber = s.InvoiceNumber,
            InvoiceDate = s.InvoiceDate,
            CompanyName = s.SellerTradeName ?? s.SellerLegalName ?? (s.Branch != null ? s.Branch.Name : string.Empty),
            CompanyGstin = s.SellerGstin,
            BranchName = s.Branch?.Name ?? string.Empty,
            CustomerName = s.CustomerName,
            DocumentType = s.DocumentType == DocumentType.GstTaxInvoice ? "GST Tax Invoice" : "Retail Cash Memo",
            SubTotal = s.SubTotal,
            DiscountAmount = s.TotalDiscountAmount,
            TaxableAmount = s.TaxableAmount,
            CgstAmount = s.CgstAmount,
            SgstAmount = s.SgstAmount,
            IgstAmount = s.IgstAmount,
            TotalTaxAmount = s.TotalTaxAmount,
            GrandTotal = s.GrandTotal,
            PaymentMethod = s.PrimaryPaymentMethod.ToString()
        }).ToList();
    }

    // ==========================================
    // INVENTORY VALUATION REPORT
    // ==========================================

    public async Task<List<InventoryValuationReportRowDto>> GetInventoryValuationReportAsync(
        Guid? branchId,
        Guid? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var query = _context.BranchStocks
            .AsNoTracking()
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Product!)
                    .ThenInclude(p => p.Category)
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Product!)
                    .ThenInclude(p => p.Brand)
            .Include(s => s.ProductVariant!)
                .ThenInclude(v => v.Unit)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            query = query.Where(s => s.BranchId == branchId.Value);
        }
        else if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            var companyBranchIds = await _context.Branches
                .Where(b => b.TenantId == tenantId && b.CompanyId == companyId.Value)
                .Select(b => b.Id)
                .ToListAsync(cancellationToken);
            query = query.Where(s => companyBranchIds.Contains(s.BranchId));
        }

        var list = await query.ToListAsync(cancellationToken);

        return list.Select(s =>
        {
            var current = s.CurrentStock;
            var cost = s.ProductVariant?.PurchasePrice ?? 0m;
            var retail = s.ProductVariant?.SellingPrice ?? 0m;
            var costVal = current * cost;
            var retailVal = current * retail;

            return new InventoryValuationReportRowDto
            {
                ProductVariantId = s.ProductVariantId,
                ProductName = s.ProductVariant?.Product?.Name ?? string.Empty,
                VariantName = s.ProductVariant?.VariantName ?? string.Empty,
                SKU = s.ProductVariant?.SKU ?? string.Empty,
                CategoryName = s.ProductVariant?.Product?.Category?.Name ?? string.Empty,
                BrandName = s.ProductVariant?.Product?.Brand?.Name ?? string.Empty,
                CurrentStock = current,
                UnitName = s.ProductVariant?.Unit?.Name ?? "Units",
                PurchaseCost = cost,
                SellingPrice = retail,
                TotalCostValue = costVal,
                TotalRetailValue = retailVal,
                PotentialGrossProfit = retailVal - costVal
            };
        }).OrderByDescending(x => x.TotalCostValue).ToList();
    }

    // ==========================================
    // STATUTORY GST SUMMARY REPORT
    // ==========================================

    public async Task<GstSummaryReportDto> GetGstSummaryReportAsync(
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        Guid? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var query = _context.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Items)
            .Where(s => s.Status == SaleStatus.Completed && s.DocumentType == DocumentType.GstTaxInvoice);

        Company? company = null;
        if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == companyId.Value, cancellationToken);
            query = query.Where(s => s.CompanyId == companyId.Value || (s.Branch != null && s.Branch.CompanyId == companyId.Value));
        }
        else if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            var br = await _context.Branches.Include(b => b.Company).FirstOrDefaultAsync(b => b.Id == branchId.Value, cancellationToken);
            company = br?.Company;
            query = query.Where(s => s.BranchId == branchId.Value);
        }
        else
        {
            // Default to first company under tenant to prevent mixing GST registrations
            company = await _context.Companies.OrderBy(c => c.LegalName).FirstOrDefaultAsync(c => c.TenantId == tenantId, cancellationToken);
            if (company != null)
            {
                query = query.Where(s => s.CompanyId == company.Id || (s.Branch != null && s.Branch.CompanyId == company.Id));
            }
        }

        if (fromDate.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc);
            query = query.Where(s => s.InvoiceDate >= fromUtc);
        }

        if (toDate.HasValue)
        {
            var endOfDay = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
            query = query.Where(s => s.InvoiceDate <= endOfDay);
        }

        var invoices = await query.ToListAsync(cancellationToken);

        var hsnMap = new Dictionary<string, HsnTaxSummaryDto>();

        foreach (var inv in invoices)
        {
            foreach (var item in inv.Items)
            {
                var hsn = string.IsNullOrWhiteSpace(item.HsnCode) ? "3209" : item.HsnCode;
                if (!hsnMap.ContainsKey(hsn))
                {
                    hsnMap[hsn] = new HsnTaxSummaryDto
                    {
                        HsnCode = hsn,
                        Description = item.ProductName,
                        RatePercentage = item.TaxRatePercentage,
                        Quantity = 0m,
                        TaxableAmount = 0m,
                        CgstAmount = 0m,
                        SgstAmount = 0m,
                        IgstAmount = 0m,
                        TotalTax = 0m
                    };
                }

                var h = hsnMap[hsn];
                h.Quantity += item.Quantity;
                h.TaxableAmount += item.TaxableAmount;
                h.CgstAmount += item.CgstAmount;
                h.SgstAmount += item.SgstAmount;
                h.IgstAmount += item.IgstAmount;
                h.TotalTax += item.TotalTaxAmount;
            }
        }

        var periodStr = fromDate.HasValue && toDate.HasValue
            ? $"{fromDate.Value:dd MMM yyyy} to {toDate.Value:dd MMM yyyy}"
            : (fromDate.HasValue ? $"From {fromDate.Value:dd MMM yyyy}" : (toDate.HasValue ? $"Until {toDate.Value:dd MMM yyyy}" : "Current Financial Year"));

        return new GstSummaryReportDto
        {
            CompanyId = company?.Id,
            CompanyName = company?.TradeName ?? company?.LegalName ?? "T.S. Tharun Paints",
            GSTIN = company?.GSTIN ?? "33EXLPS0720R2ZV",
            Period = periodStr,
            TotalInvoices = invoices.Count,
            TotalInvoiceAmount = invoices.Sum(i => i.GrandTotal),
            TotalTaxableAmount = invoices.Sum(i => i.TaxableAmount),
            TotalCgstAmount = invoices.Sum(i => i.CgstAmount),
            TotalSgstAmount = invoices.Sum(i => i.SgstAmount),
            TotalIgstAmount = invoices.Sum(i => i.IgstAmount),
            TotalTaxCollected = invoices.Sum(i => i.TotalTaxAmount),
            HsnSummaries = hsnMap.Values.OrderBy(h => h.HsnCode).ToList()
        };
    }

    // ==========================================
    // OUTSTANDING BALANCES REPORT
    // ==========================================

    public async Task<OutstandingReportDto> GetOutstandingReportAsync(CancellationToken cancellationToken = default)
    {
        var custs = await _context.Customers
            .Where(c => c.IsActive && c.OutstandingBalance > 0)
            .OrderByDescending(c => c.OutstandingBalance)
            .Select(c => new CustomerOutstandingDto
            {
                CustomerId = c.Id,
                Code = c.Code,
                Name = c.Name,
                Phone = c.Phone,
                BalanceDue = c.OutstandingBalance,
                CreditLimit = c.CreditLimit
            })
            .ToListAsync(cancellationToken);

        var sups = await _context.Suppliers
            .Where(s => s.IsActive && s.OutstandingBalance > 0)
            .OrderByDescending(s => s.OutstandingBalance)
            .Select(s => new SupplierOutstandingDto
            {
                SupplierId = s.Id,
                Code = s.Code,
                Name = s.Name,
                Phone = s.Phone,
                BalanceDue = s.OutstandingBalance,
                CreditPeriodDays = s.CreditPeriodDays
            })
            .ToListAsync(cancellationToken);

        return new OutstandingReportDto
        {
            TotalReceivableFromCustomers = custs.Sum(c => c.BalanceDue),
            TotalPayableToSuppliers = sups.Sum(s => s.BalanceDue),
            CustomersDue = custs,
            SuppliersDue = sups
        };
    }

    // ==========================================
    // CSV EXPORTS
    // ==========================================

    public async Task<byte[]> ExportSalesReportCsvAsync(
        SalesReportFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var rows = await GetSalesReportAsync(request, cancellationToken);
        var sb = new StringBuilder();
        sb.AppendLine("Invoice Number,Date,Branch,Customer,Document Type,SubTotal,Discount,Taxable,CGST,SGST,IGST,Total Tax,Grand Total,Payment Method");

        foreach (var r in rows)
        {
            sb.AppendLine($"\"{r.InvoiceNumber}\",\"{r.InvoiceDate:yyyy-MM-dd HH:mm}\",\"{r.BranchName}\",\"{r.CustomerName}\",\"{r.DocumentType}\",{r.SubTotal},{r.DiscountAmount},{r.TaxableAmount},{r.CgstAmount},{r.SgstAmount},{r.IgstAmount},{r.TotalTaxAmount},{r.GrandTotal},\"{r.PaymentMethod}\"");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportInventoryValuationCsvAsync(
        Guid? branchId,
        Guid? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await GetInventoryValuationReportAsync(branchId, companyId, cancellationToken);
        var sb = new StringBuilder();
        sb.AppendLine("Product Name,Variant,SKU,Category,Brand,Current Stock,Unit,Cost Price,Selling Price,Total Cost Value,Total Retail Value,Potential Profit");

        foreach (var r in rows)
        {
            sb.AppendLine($"\"{r.ProductName}\",\"{r.VariantName}\",\"{r.SKU}\",\"{r.CategoryName}\",\"{r.BrandName}\",{r.CurrentStock},\"{r.UnitName}\",{r.PurchaseCost},{r.SellingPrice},{r.TotalCostValue},{r.TotalRetailValue},{r.PotentialGrossProfit}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}
