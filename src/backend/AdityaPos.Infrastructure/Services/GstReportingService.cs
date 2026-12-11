using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Expenses;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class GstReportingService : IGstReportingService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;

    // Standard Indian GSTIN Regex: 15 alphanumeric characters
    // Example: 33EXLPS0720R1ZW
    private static readonly Regex GstinRegex = new(
        @"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public GstReportingService(AppDbContext context, ICurrentTenantService currentTenantService)
    {
        _context = context;
        _currentTenantService = currentTenantService;
    }

    private Guid RequireTenantId()
    {
        return _currentTenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context is required for GST reporting operations.");
    }

    // ==========================================
    // 1. SALES GST REGISTER (GSTR-1 WORKUP)
    // ==========================================

    public async Task<GstSalesRegisterResponseDto> GetSalesGstRegisterAsync(
        GstSalesRegisterFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        var query = _context.Sales
            .Include(s => s.Items)
                .ThenInclude(i => i.ProductVariant)
                    .ThenInclude(pv => pv!.Product)
            .Include(s => s.Customer)
            .Include(s => s.Branch)
            .Where(s => s.CompanyId == request.CompanyId && s.Status == SaleStatus.Completed);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            query = query.Where(s => s.BranchId == request.BranchId.Value);

        if (request.FromDate.HasValue)
            query = query.Where(s => s.InvoiceDate >= request.FromDate.Value.Date);

        if (request.ToDate.HasValue)
            query = query.Where(s => s.InvoiceDate < request.ToDate.Value.Date.AddDays(1));

        var sales = await query
            .OrderBy(s => s.InvoiceDate)
            .ThenBy(s => s.InvoiceNumber)
            .ToListAsync(cancellationToken);

        var rows = new List<GstSalesRegisterRowDto>();
        var sellerState = company.StateCode ?? "33";

        foreach (var s in sales)
        {
            var custGstin = s.CustomerGstin ?? s.Customer?.GSTIN;
            var custState = s.Customer?.StateCode ?? (!string.IsNullOrWhiteSpace(custGstin) && custGstin.Length >= 2 ? custGstin.Substring(0, 2) : (s.IgstAmount > 0 ? "32" : sellerState));
            var isInterstate = s.IgstAmount > 0 || !string.Equals(custState, sellerState, StringComparison.OrdinalIgnoreCase);

            GstSupplyType supplyType;
            if (!string.IsNullOrWhiteSpace(custGstin) && IsValidGstinFormat(custGstin))
            {
                supplyType = GstSupplyType.B2B;
            }
            else if (isInterstate && s.GrandTotal > 250000m)
            {
                supplyType = GstSupplyType.B2CL;
            }
            else
            {
                supplyType = GstSupplyType.B2CS;
            }

            // If user filtered by supply type
            if (request.SupplyType.HasValue && supplyType != request.SupplyType.Value)
                continue;

            // Group by HSN and tax rate across items if available, or generate itemized rows
            if (s.Items != null && s.Items.Any())
            {
                var itemGroups = s.Items
                    .GroupBy(i => new
                    {
                        Hsn = !string.IsNullOrWhiteSpace(i.HsnCode)
                            ? i.HsnCode
                            : (i.ProductVariant?.Product?.HsnCode ?? "3209"),
                        Rate = i.TaxRatePercentage
                    });

                foreach (var g in itemGroups)
                {
                    if (!string.IsNullOrWhiteSpace(request.HsnCode) &&
                        !string.Equals(g.Key.Hsn, request.HsnCode.Trim(), StringComparison.OrdinalIgnoreCase))
                        continue;

                    var taxable = g.Sum(x => x.TaxableAmount);
                    var cgst = g.Sum(x => x.CgstAmount);
                    var sgst = g.Sum(x => x.SgstAmount);
                    var igst = g.Sum(x => x.IgstAmount);
                    var tax = g.Sum(x => x.TotalTaxAmount);
                    var total = g.Sum(x => x.LineTotal);

                    rows.Add(new GstSalesRegisterRowDto
                    {
                        SaleId = s.Id,
                        InvoiceNumber = s.InvoiceNumber,
                        InvoiceDate = s.InvoiceDate,
                        CustomerName = s.CustomerName,
                        CustomerGstin = custGstin,
                        CustomerStateCode = custState,
                        PlaceOfSupply = $"{custState} - {GetStateName(custState)}",
                        DocumentType = "Tax Invoice",
                        SupplyType = supplyType,
                        HsnCode = g.Key.Hsn,
                        Quantity = g.Sum(x => x.Quantity),
                        TaxRatePercentage = g.Key.Rate,
                        TaxableValue = taxable,
                        CgstAmount = cgst,
                        SgstAmount = sgst,
                        IgstAmount = igst,
                        CessAmount = 0m,
                        TotalTaxAmount = tax,
                        InvoiceTotalValue = total,
                        BranchCode = s.Branch?.BranchCode ?? string.Empty,
                        BranchName = s.Branch?.Name ?? string.Empty,
                        IsReverseCharge = false
                    });
                }
            }
            else
            {
                // Fallback for sales without loaded items
                if (!string.IsNullOrWhiteSpace(request.HsnCode))
                    continue;

                rows.Add(new GstSalesRegisterRowDto
                {
                    SaleId = s.Id,
                    InvoiceNumber = s.InvoiceNumber,
                    InvoiceDate = s.InvoiceDate,
                    CustomerName = s.CustomerName,
                    CustomerGstin = custGstin,
                    CustomerStateCode = custState,
                    PlaceOfSupply = $"{custState} - {GetStateName(custState)}",
                    DocumentType = "Tax Invoice",
                    SupplyType = supplyType,
                    HsnCode = "3209",
                    Quantity = 1.00m,
                    TaxRatePercentage = s.TaxableAmount > 0 ? Math.Round((s.TotalTaxAmount / s.TaxableAmount) * 100m, 2) : 18m,
                    TaxableValue = s.TaxableAmount,
                    CgstAmount = s.CgstAmount,
                    SgstAmount = s.SgstAmount,
                    IgstAmount = s.IgstAmount,
                    CessAmount = 0m,
                    TotalTaxAmount = s.TotalTaxAmount,
                    InvoiceTotalValue = s.GrandTotal,
                    BranchCode = s.Branch?.BranchCode ?? string.Empty,
                    BranchName = s.Branch?.Name ?? string.Empty,
                    IsReverseCharge = false
                });
            }
        }

        // Outward Returns / Credit Notes
        var returnsQuery = _context.SalesReturns
            .Include(r => r.OriginalSale)
                .ThenInclude(os => os!.Customer)
            .Include(r => r.Branch)
            .Where(r => r.OriginalSale != null && r.OriginalSale.CompanyId == request.CompanyId);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            returnsQuery = returnsQuery.Where(r => r.BranchId == request.BranchId.Value);

        if (request.FromDate.HasValue)
            returnsQuery = returnsQuery.Where(r => r.ReturnDate >= request.FromDate.Value.Date);

        if (request.ToDate.HasValue)
            returnsQuery = returnsQuery.Where(r => r.ReturnDate < request.ToDate.Value.Date.AddDays(1));

        var returns = await returnsQuery.ToListAsync(cancellationToken);

        foreach (var ret in returns)
        {
            var origSale = ret.OriginalSale!;
            var custGstin = origSale.CustomerGstin ?? origSale.Customer?.GSTIN;
            var custState = origSale.Customer?.StateCode ?? sellerState;
            var isRegistered = !string.IsNullOrWhiteSpace(custGstin);
            var supplyType = isRegistered ? GstSupplyType.CreditDebitNoteRegistered : GstSupplyType.CreditDebitNoteUnregistered;

            if (request.SupplyType.HasValue && supplyType != request.SupplyType.Value)
                continue;

            // Proportionate tax on return refund
            decimal taxRatio = origSale.GrandTotal > 0 ? (origSale.TotalTaxAmount / origSale.GrandTotal) : 0.18m;
            decimal retTax = Math.Round(ret.RefundAmount * taxRatio, 2);
            decimal retTaxable = ret.RefundAmount - retTax;

            decimal retCgst = 0m, retSgst = 0m, retIgst = 0m;
            if (origSale.IgstAmount > 0)
            {
                retIgst = retTax;
            }
            else
            {
                retCgst = Math.Round(retTax / 2m, 2);
                retSgst = retTax - retCgst;
            }

            rows.Add(new GstSalesRegisterRowDto
            {
                SaleId = origSale.Id,
                InvoiceNumber = ret.ReturnNumber,
                InvoiceDate = ret.ReturnDate,
                CustomerName = origSale.CustomerName,
                CustomerGstin = custGstin,
                CustomerStateCode = custState,
                PlaceOfSupply = $"{custState} - {GetStateName(custState)}",
                DocumentType = "Credit Note",
                SupplyType = supplyType,
                HsnCode = "3209",
                TaxRatePercentage = origSale.TaxableAmount > 0 ? Math.Round((origSale.TotalTaxAmount / origSale.TaxableAmount) * 100m, 2) : 18m,
                TaxableValue = -retTaxable,
                CgstAmount = -retCgst,
                SgstAmount = -retSgst,
                IgstAmount = -retIgst,
                CessAmount = 0m,
                TotalTaxAmount = -retTax,
                InvoiceTotalValue = -ret.RefundAmount,
                CreditNoteReference = origSale.InvoiceNumber,
                BranchCode = ret.Branch?.BranchCode ?? string.Empty,
                BranchName = ret.Branch?.Name ?? string.Empty,
                IsReverseCharge = false
            });
        }

        var response = new GstSalesRegisterResponseDto
        {
            CompanyId = company.Id,
            CompanyName = company.LegalName,
            GSTIN = company.GSTIN ?? string.Empty,
            StateCode = sellerState,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            TotalTaxableValue = rows.Sum(r => r.TaxableValue),
            TotalCgst = rows.Sum(r => r.CgstAmount),
            TotalSgst = rows.Sum(r => r.SgstAmount),
            TotalIgst = rows.Sum(r => r.IgstAmount),
            TotalCess = rows.Sum(r => r.CessAmount),
            TotalTax = rows.Sum(r => r.TotalTaxAmount),
            TotalInvoiceValue = rows.Sum(r => r.InvoiceTotalValue),
            TotalInvoicesCount = rows.Count,
            B2BCount = rows.Count(r => r.SupplyType == GstSupplyType.B2B),
            B2CLCount = rows.Count(r => r.SupplyType == GstSupplyType.B2CL),
            B2CSCount = rows.Count(r => r.SupplyType == GstSupplyType.B2CS),
            CreditNotesCount = rows.Count(r => r.DocumentType == "Credit Note"),
            Rows = rows
        };

        return response;
    }

    // ==========================================
    // 2. PURCHASE GST REGISTER (GSTR-2B WORKUP)
    // ==========================================

    public async Task<GstPurchaseRegisterResponseDto> GetPurchaseGstRegisterAsync(
        GstPurchaseRegisterFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {request.CompanyId} not found.");

        var buyerState = company.StateCode ?? "33";

        // 1. Supplier Invoices (Goods)
        var invQuery = _context.SupplierInvoices
            .Include(si => si.Supplier)
            .Include(si => si.Branch)
            .Include(si => si.PurchaseReceipt)
                .ThenInclude(pr => pr!.Items)
                    .ThenInclude(pri => pri.ProductVariant)
                        .ThenInclude(pv => pv!.Product)
            .Where(si => si.CompanyId == request.CompanyId && si.Status == SupplierInvoiceStatus.Posted);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            invQuery = invQuery.Where(si => si.BranchId == request.BranchId.Value);

        if (request.SupplierId.HasValue)
            invQuery = invQuery.Where(si => si.SupplierId == request.SupplierId.Value);

        if (request.FromDate.HasValue)
            invQuery = invQuery.Where(si => si.InvoiceDate >= request.FromDate.Value.Date);

        if (request.ToDate.HasValue)
            invQuery = invQuery.Where(si => si.InvoiceDate < request.ToDate.Value.Date.AddDays(1));

        var invoices = await invQuery
            .OrderBy(si => si.InvoiceDate)
            .ThenBy(si => si.InternalInvoiceNumber)
            .ToListAsync(cancellationToken);

        var rows = new List<GstPurchaseRegisterRowDto>();

        foreach (var inv in invoices)
        {
            var suppGstin = inv.Supplier?.GSTIN;
            var suppState = !string.IsNullOrWhiteSpace(suppGstin) && suppGstin.Length >= 2
                ? suppGstin.Substring(0, 2)
                : (inv.Supplier?.State ?? buyerState);

            var isInterstate = !string.Equals(suppState, buyerState, StringComparison.OrdinalIgnoreCase);

            decimal cgst = 0m, sgst = 0m, igst = 0m;
            if (inv.TaxAmount > 0)
            {
                if (isInterstate)
                {
                    igst = inv.TaxAmount;
                }
                else
                {
                    cgst = Math.Round(inv.TaxAmount / 2m, 2);
                    sgst = inv.TaxAmount - cgst;
                }
            }

            var rate = inv.TaxableAmount > 0 ? Math.Round((inv.TaxAmount / inv.TaxableAmount) * 100m, 2) : 18m;
            var hsn = inv.PurchaseReceipt?.Items?.FirstOrDefault()?.ProductVariant?.Product?.HsnCode ?? "3208";

            var itcElig = ItcEligibility.Inputs;
            if (request.ItcEligibility.HasValue && itcElig != request.ItcEligibility.Value)
                continue;

            rows.Add(new GstPurchaseRegisterRowDto
            {
                SourceDocumentId = inv.Id,
                SupplierInvoiceNumber = inv.SupplierInvoiceNumber,
                InternalInvoiceNumber = inv.InternalInvoiceNumber,
                InvoiceDate = inv.InvoiceDate,
                SupplierName = inv.Supplier?.Name ?? "Supplier",
                SupplierGstin = suppGstin,
                SupplierStateCode = suppState,
                PlaceOfSupply = $"{suppState} - {GetStateName(suppState)}",
                DocumentType = "Purchase Invoice",
                HsnCode = hsn,
                TaxRatePercentage = rate,
                TaxableValue = inv.TaxableAmount,
                CgstAmount = cgst,
                SgstAmount = sgst,
                IgstAmount = igst,
                TotalTaxAmount = inv.TaxAmount,
                InvoiceTotalValue = inv.GrandTotal,
                ItcEligibility = itcElig,
                BranchCode = inv.Branch?.BranchCode ?? string.Empty,
                BranchName = inv.Branch?.Name ?? string.Empty
            });
        }

        // 2. Claimable Operating Expenses (Services Input Tax from Phase 9)
        var expQuery = _context.ExpenseVouchers
            .Include(ev => ev.Branch)
            .Include(ev => ev.ExpenseCategory)
            .Where(ev => ev.CompanyId == request.CompanyId && ev.Status == ExpenseStatus.Posted && ev.IsGstClaimable);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            expQuery = expQuery.Where(ev => ev.BranchId == request.BranchId.Value);

        if (request.FromDate.HasValue)
            expQuery = expQuery.Where(ev => ev.ExpenseDate >= request.FromDate.Value.Date);

        if (request.ToDate.HasValue)
            expQuery = expQuery.Where(ev => ev.ExpenseDate < request.ToDate.Value.Date.AddDays(1));

        var expenses = await expQuery.ToListAsync(cancellationToken);

        foreach (var exp in expenses)
        {
            var itcElig = ItcEligibility.InputServices;
            if (request.ItcEligibility.HasValue && itcElig != request.ItcEligibility.Value)
                continue;

            decimal totalTax = exp.CgstAmount + exp.SgstAmount + exp.IgstAmount;
            decimal taxable = exp.TaxableAmount > 0 ? exp.TaxableAmount : exp.Amount - totalTax;
            decimal rate = taxable > 0 ? Math.Round((totalTax / taxable) * 100m, 2) : 18m;

            rows.Add(new GstPurchaseRegisterRowDto
            {
                SourceDocumentId = exp.Id,
                SupplierInvoiceNumber = exp.ReferenceNumber ?? exp.VoucherNumber,
                InternalInvoiceNumber = exp.VoucherNumber,
                InvoiceDate = exp.ExpenseDate,
                SupplierName = exp.Payee,
                SupplierGstin = null, // Documented in validation exception if missing
                SupplierStateCode = buyerState,
                PlaceOfSupply = $"{buyerState} - {GetStateName(buyerState)}",
                DocumentType = "Expense Voucher",
                HsnCode = "9983", // SAC for services
                TaxRatePercentage = rate,
                TaxableValue = taxable,
                CgstAmount = exp.CgstAmount,
                SgstAmount = exp.SgstAmount,
                IgstAmount = exp.IgstAmount,
                TotalTaxAmount = totalTax,
                InvoiceTotalValue = exp.Amount,
                ItcEligibility = itcElig,
                BranchCode = exp.Branch?.BranchCode ?? string.Empty,
                BranchName = exp.Branch?.Name ?? string.Empty
            });
        }

        // 3. Purchase Returns / Supplier Debit Notes
        var retQuery = _context.SupplierReturns
            .Include(sr => sr.Supplier)
            .Include(sr => sr.Branch)
            .Include(sr => sr.SupplierInvoice)
            .Where(sr => sr.SupplierInvoice != null && sr.SupplierInvoice.CompanyId == request.CompanyId);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
            retQuery = retQuery.Where(sr => sr.BranchId == request.BranchId.Value);

        if (request.FromDate.HasValue)
            retQuery = retQuery.Where(sr => sr.ReturnDate >= request.FromDate.Value.Date);

        if (request.ToDate.HasValue)
            retQuery = retQuery.Where(sr => sr.ReturnDate < request.ToDate.Value.Date.AddDays(1));

        var purchaseReturns = await retQuery.ToListAsync(cancellationToken);

        foreach (var ret in purchaseReturns)
        {
            var origInv = ret.SupplierInvoice!;
            decimal taxRatio = origInv.GrandTotal > 0 ? (origInv.TaxAmount / origInv.GrandTotal) : 0.18m;
            decimal retTax = Math.Round(ret.TotalAmount * taxRatio, 2);
            decimal retTaxable = ret.TotalAmount - retTax;

            var suppGstin = ret.Supplier?.GSTIN;
            var suppState = !string.IsNullOrWhiteSpace(suppGstin) && suppGstin.Length >= 2
                ? suppGstin.Substring(0, 2)
                : buyerState;

            var isInterstate = !string.Equals(suppState, buyerState, StringComparison.OrdinalIgnoreCase);

            decimal retCgst = 0m, retSgst = 0m, retIgst = 0m;
            if (isInterstate)
            {
                retIgst = retTax;
            }
            else
            {
                retCgst = Math.Round(retTax / 2m, 2);
                retSgst = retTax - retCgst;
            }

            rows.Add(new GstPurchaseRegisterRowDto
            {
                SourceDocumentId = ret.Id,
                SupplierInvoiceNumber = ret.ReturnNumber,
                InternalInvoiceNumber = ret.ReturnNumber,
                InvoiceDate = ret.ReturnDate,
                SupplierName = ret.Supplier?.Name ?? "Supplier",
                SupplierGstin = suppGstin,
                SupplierStateCode = suppState,
                PlaceOfSupply = $"{suppState} - {GetStateName(suppState)}",
                DocumentType = "Debit Note",
                HsnCode = "3208",
                TaxRatePercentage = 18m,
                TaxableValue = -retTaxable,
                CgstAmount = -retCgst,
                SgstAmount = -retSgst,
                IgstAmount = -retIgst,
                TotalTaxAmount = -retTax,
                InvoiceTotalValue = -ret.TotalAmount,
                ReturnOrCreditNoteReference = origInv.SupplierInvoiceNumber,
                ItcEligibility = ItcEligibility.Inputs,
                BranchCode = ret.Branch?.BranchCode ?? string.Empty,
                BranchName = ret.Branch?.Name ?? string.Empty
            });
        }

        var response = new GstPurchaseRegisterResponseDto
        {
            CompanyId = company.Id,
            CompanyName = company.LegalName,
            GSTIN = company.GSTIN ?? string.Empty,
            StateCode = buyerState,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            TotalTaxableValue = rows.Sum(r => r.TaxableValue),
            TotalCgst = rows.Sum(r => r.CgstAmount),
            TotalSgst = rows.Sum(r => r.SgstAmount),
            TotalIgst = rows.Sum(r => r.IgstAmount),
            TotalTax = rows.Sum(r => r.TotalTaxAmount),
            TotalInvoiceValue = rows.Sum(r => r.InvoiceTotalValue),
            TotalInvoicesCount = rows.Count,
            EligibleItcTotal = rows.Where(r => r.ItcEligibility != ItcEligibility.IneligibleBlocked).Sum(r => r.TotalTaxAmount),
            IneligibleItcTotal = rows.Where(r => r.ItcEligibility == ItcEligibility.IneligibleBlocked).Sum(r => r.TotalTaxAmount),
            Rows = rows
        };

        return response;
    }

    // ==========================================
    // 3. COMPREHENSIVE GST SUMMARY (GSTR-3B WORKUP)
    // ==========================================

    public async Task<GstComprehensiveSummaryDto> GetComprehensiveGstSummaryAsync(
        Guid companyId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var salesRegister = await GetSalesGstRegisterAsync(new GstSalesRegisterFilterRequest
        {
            CompanyId = companyId,
            BranchId = branchId,
            FromDate = fromDate,
            ToDate = toDate
        }, cancellationToken);

        var purchaseRegister = await GetPurchaseGstRegisterAsync(new GstPurchaseRegisterFilterRequest
        {
            CompanyId = companyId,
            BranchId = branchId,
            FromDate = fromDate,
            ToDate = toDate
        }, cancellationToken);

        var salesRows = salesRegister.Rows.Where(r => r.DocumentType != "Credit Note").ToList();
        var salesReturnRows = salesRegister.Rows.Where(r => r.DocumentType == "Credit Note").ToList();

        var purchaseRows = purchaseRegister.Rows.Where(r => r.DocumentType == "Purchase Invoice").ToList();
        var expenseRows = purchaseRegister.Rows.Where(r => r.DocumentType == "Expense Voucher").ToList();
        var purchaseReturnRows = purchaseRegister.Rows.Where(r => r.DocumentType == "Debit Note").ToList();

        // Outward Calculations
        decimal grossSalesTaxable = salesRows.Sum(r => r.TaxableValue);
        decimal grossOutputCgst = salesRows.Sum(r => r.CgstAmount);
        decimal grossOutputSgst = salesRows.Sum(r => r.SgstAmount);
        decimal grossOutputIgst = salesRows.Sum(r => r.IgstAmount);
        decimal grossOutputCess = salesRows.Sum(r => r.CessAmount);
        decimal grossOutputTax = salesRows.Sum(r => r.TotalTaxAmount);

        // Sales Returns / Credit Notes (stored as negative values in rows, we take absolute for deduction display)
        decimal salesRetTaxable = Math.Abs(salesReturnRows.Sum(r => r.TaxableValue));
        decimal salesRetCgst = Math.Abs(salesReturnRows.Sum(r => r.CgstAmount));
        decimal salesRetSgst = Math.Abs(salesReturnRows.Sum(r => r.SgstAmount));
        decimal salesRetIgst = Math.Abs(salesReturnRows.Sum(r => r.IgstAmount));

        decimal netOutwardTaxable = grossSalesTaxable - salesRetTaxable;
        decimal netOutputCgst = grossOutputCgst - salesRetCgst;
        decimal netOutputSgst = grossOutputSgst - salesRetSgst;
        decimal netOutputIgst = grossOutputIgst - salesRetIgst;
        decimal netTotalOutputTax = netOutputCgst + netOutputSgst + netOutputIgst + grossOutputCess;

        // Inward Supplies & ITC Calculations
        decimal grossPurchasesTaxable = purchaseRows.Sum(r => r.TaxableValue);
        decimal purchasesInputCgst = purchaseRows.Sum(r => r.CgstAmount);
        decimal purchasesInputSgst = purchaseRows.Sum(r => r.SgstAmount);
        decimal purchasesInputIgst = purchaseRows.Sum(r => r.IgstAmount);

        decimal expensesTaxable = expenseRows.Sum(r => r.TaxableValue);
        decimal expensesInputCgst = expenseRows.Sum(r => r.CgstAmount);
        decimal expensesInputSgst = expenseRows.Sum(r => r.SgstAmount);
        decimal expensesInputIgst = expenseRows.Sum(r => r.IgstAmount);

        decimal purchaseRetTaxable = Math.Abs(purchaseReturnRows.Sum(r => r.TaxableValue));
        decimal purchaseRetCgst = Math.Abs(purchaseReturnRows.Sum(r => r.CgstAmount));
        decimal purchaseRetSgst = Math.Abs(purchaseReturnRows.Sum(r => r.SgstAmount));
        decimal purchaseRetIgst = Math.Abs(purchaseReturnRows.Sum(r => r.IgstAmount));

        decimal totalInputCgst = purchasesInputCgst + expensesInputCgst - purchaseRetCgst;
        decimal totalInputSgst = purchasesInputSgst + expensesInputSgst - purchaseRetSgst;
        decimal totalInputIgst = purchasesInputIgst + expensesInputIgst - purchaseRetIgst;
        decimal totalItcAvailable = totalInputCgst + totalInputSgst + totalInputIgst;

        // Indicative Net Payable (informative preparation workup)
        decimal payableCgst = Math.Max(0m, netOutputCgst - totalInputCgst);
        decimal payableSgst = Math.Max(0m, netOutputSgst - totalInputSgst);
        decimal payableIgst = Math.Max(0m, netOutputIgst - totalInputIgst);
        decimal netPayable = payableCgst + payableSgst + payableIgst;

        // HSN summaries
        var hsnSummaries = salesRegister.Rows
            .GroupBy(r => new { r.HsnCode, r.TaxRatePercentage })
            .Select(g => new HsnTaxSummaryDto
            {
                HsnCode = g.Key.HsnCode ?? "3209",
                Description = GetHsnDescription(g.Key.HsnCode),
                Quantity = g.Sum(x => x.Quantity),
                TaxableAmount = g.Sum(x => x.TaxableValue),
                RatePercentage = g.Key.TaxRatePercentage,
                CgstAmount = g.Sum(x => x.CgstAmount),
                SgstAmount = g.Sum(x => x.SgstAmount),
                IgstAmount = g.Sum(x => x.IgstAmount),
                TotalTax = g.Sum(x => x.TotalTaxAmount)
            })
            .OrderBy(h => h.HsnCode)
            .ToList();

        var periodText = fromDate.HasValue && toDate.HasValue
            ? $"{fromDate.Value:dd MMM yyyy} to {toDate.Value:dd MMM yyyy}"
            : "All Recorded Transactions";

        return new GstComprehensiveSummaryDto
        {
            CompanyId = salesRegister.CompanyId,
            CompanyName = salesRegister.CompanyName,
            GSTIN = salesRegister.GSTIN,
            StateCode = salesRegister.StateCode,
            PeriodDescription = periodText,
            FromDate = fromDate,
            ToDate = toDate,

            GrossSalesTaxable = grossSalesTaxable,
            GrossOutputCgst = grossOutputCgst,
            GrossOutputSgst = grossOutputSgst,
            GrossOutputIgst = grossOutputIgst,
            GrossOutputCess = grossOutputCess,
            GrossOutputTotalTax = grossOutputTax,

            SalesReturnsTaxable = salesRetTaxable,
            SalesReturnsCgst = salesRetCgst,
            SalesReturnsSgst = salesRetSgst,
            SalesReturnsIgst = salesRetIgst,

            NetOutwardTaxable = netOutwardTaxable,
            NetOutputCgst = netOutputCgst,
            NetOutputSgst = netOutputSgst,
            NetOutputIgst = netOutputIgst,
            NetTotalOutputTax = netTotalOutputTax,

            GrossPurchasesTaxable = grossPurchasesTaxable,
            PurchasesInputCgst = purchasesInputCgst,
            PurchasesInputSgst = purchasesInputSgst,
            PurchasesInputIgst = purchasesInputIgst,

            OperatingExpensesTaxable = expensesTaxable,
            ExpensesInputCgst = expensesInputCgst,
            ExpensesInputSgst = expensesInputSgst,
            ExpensesInputIgst = expensesInputIgst,

            PurchaseReturnsTaxable = purchaseRetTaxable,
            PurchaseReturnsCgst = purchaseRetCgst,
            PurchaseReturnsSgst = purchaseRetSgst,
            PurchaseReturnsIgst = purchaseRetIgst,

            TotalInputCgstAvailable = totalInputCgst,
            TotalInputSgstAvailable = totalInputSgst,
            TotalInputIgstAvailable = totalInputIgst,
            TotalItcAvailable = totalItcAvailable,
            IneligibleOrBlockedItc = purchaseRegister.IneligibleItcTotal,

            IndicativePayableCgst = payableCgst,
            IndicativePayableSgst = payableSgst,
            IndicativePayableIgst = payableIgst,
            IndicativeNetPayableTax = netPayable,

            TotalSalesCount = salesRows.Count,
            TotalPurchasesCount = purchaseRows.Count,
            TotalExpensesCount = expenseRows.Count,
            TotalReturnsCount = salesReturnRows.Count + purchaseReturnRows.Count,

            HsnSummaries = hsnSummaries
        };
    }

    // ==========================================
    // 4. GST VALIDATION & EXCEPTION REPORT
    // ==========================================

    public async Task<GstValidationExceptionReportDto> ValidateGstComplianceAsync(
        Guid companyId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == companyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Company {companyId} not found.");

        var findings = new List<GstValidationFindingDto>();
        var companyGstin = company.GSTIN ?? string.Empty;
        var sellerState = company.StateCode ?? "33";

        // 1. Audit Sales
        var salesQuery = _context.Sales
            .Include(s => s.Customer)
            .Include(s => s.Branch)
            .Include(s => s.Items)
                .ThenInclude(i => i.ProductVariant)
                    .ThenInclude(pv => pv!.Product)
            .Where(s => s.CompanyId == companyId && s.Status == SaleStatus.Completed);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            salesQuery = salesQuery.Where(s => s.BranchId == branchId.Value);

        if (fromDate.HasValue)
            salesQuery = salesQuery.Where(s => s.InvoiceDate >= fromDate.Value.Date);

        if (toDate.HasValue)
            salesQuery = salesQuery.Where(s => s.InvoiceDate < toDate.Value.Date.AddDays(1));

        var sales = await salesQuery.ToListAsync(cancellationToken);

        // Check for duplicate invoice numbers
        var duplicateInvoices = sales
            .GroupBy(s => s.InvoiceNumber)
            .Where(g => g.Count() > 1);

        foreach (var dup in duplicateInvoices)
        {
            findings.Add(new GstValidationFindingDto
            {
                DocumentType = "Sale",
                DocumentId = dup.First().Id,
                DocumentNumber = dup.Key,
                DocumentDate = dup.First().InvoiceDate,
                BranchName = dup.First().Branch?.Name ?? "Branch",
                Severity = GstValidationSeverity.Error,
                ErrorCode = GstValidationErrorCode.DuplicateInvoiceNumber,
                ErrorTitle = "Duplicate Invoice Number Detected",
                Description = $"Invoice number '{dup.Key}' appears {dup.Count()} times within the same company.",
                AffectedField = "InvoiceNumber",
                ExpectedValue = "Unique per company",
                ActualValue = $"{dup.Count()} occurrences"
            });
        }

        foreach (var s in sales)
        {
            var custGstin = s.CustomerGstin ?? s.Customer?.GSTIN;
            var custState = s.Customer?.StateCode ?? (!string.IsNullOrWhiteSpace(custGstin) && custGstin.Length >= 2 ? custGstin.Substring(0, 2) : sellerState);
            var isInterstate = !string.Equals(custState, sellerState, StringComparison.OrdinalIgnoreCase);

            // A. Check Seller GSTIN Association
            if (!string.IsNullOrWhiteSpace(s.SellerGstin) && !string.Equals(s.SellerGstin, companyGstin, StringComparison.OrdinalIgnoreCase))
            {
                findings.Add(new GstValidationFindingDto
                {
                    DocumentType = "Sale",
                    DocumentId = s.Id,
                    DocumentNumber = s.InvoiceNumber,
                    DocumentDate = s.InvoiceDate,
                    BranchName = s.Branch?.Name ?? "Branch",
                    Severity = GstValidationSeverity.Error,
                    ErrorCode = GstValidationErrorCode.CrossCompanyGstinMismatch,
                    ErrorTitle = "Seller GSTIN Mismatch",
                    Description = $"Invoice is stamped with seller GSTIN '{s.SellerGstin}', but company active GSTIN is '{companyGstin}'.",
                    AffectedField = "SellerGstin",
                    ExpectedValue = companyGstin,
                    ActualValue = s.SellerGstin
                });
            }

            // B. Invalid GSTIN Format
            if (!string.IsNullOrWhiteSpace(custGstin) && !IsValidGstinFormat(custGstin))
            {
                findings.Add(new GstValidationFindingDto
                {
                    DocumentType = "Sale",
                    DocumentId = s.Id,
                    DocumentNumber = s.InvoiceNumber,
                    DocumentDate = s.InvoiceDate,
                    BranchName = s.Branch?.Name ?? "Branch",
                    Severity = GstValidationSeverity.Error,
                    ErrorCode = GstValidationErrorCode.InvalidGstinFormat,
                    ErrorTitle = "Invalid Customer GSTIN Format",
                    Description = $"Customer GSTIN '{custGstin}' is not a valid 15-character alphanumeric GSTIN.",
                    AffectedField = "CustomerGstin",
                    ExpectedValue = "15-character statutory GSTIN (e.g. 33EXLPS0720R1ZW)",
                    ActualValue = custGstin
                });
            }

            // C. Missing HSN / SAC on line items
            if (s.Items != null && s.Items.Any())
            {
                var missingHsnItems = s.Items
                    .Where(i => string.IsNullOrWhiteSpace(i.HsnCode) && string.IsNullOrWhiteSpace(i.ProductVariant?.Product?.HsnCode))
                    .ToList();

                if (missingHsnItems.Any())
                {
                    findings.Add(new GstValidationFindingDto
                    {
                        DocumentType = "Sale",
                        DocumentId = s.Id,
                        DocumentNumber = s.InvoiceNumber,
                        DocumentDate = s.InvoiceDate,
                        BranchName = s.Branch?.Name ?? "Branch",
                        Severity = GstValidationSeverity.Warning,
                        ErrorCode = GstValidationErrorCode.MissingHsnSacCode,
                        ErrorTitle = "Missing HSN Code on Items",
                        Description = $"{missingHsnItems.Count} line items in this invoice do not have an HSN/SAC code assigned.",
                        AffectedField = "HsnCode",
                        ExpectedValue = "4 to 8 digit HSN code",
                        ActualValue = "Empty"
                    });
                }

                // D. Line item tax vs Header tax discrepancy
                var itemsTaxSum = s.Items.Sum(i => i.TotalTaxAmount);
                if (Math.Abs(itemsTaxSum - s.TotalTaxAmount) > 0.05m)
                {
                    findings.Add(new GstValidationFindingDto
                    {
                        DocumentType = "Sale",
                        DocumentId = s.Id,
                        DocumentNumber = s.InvoiceNumber,
                        DocumentDate = s.InvoiceDate,
                        BranchName = s.Branch?.Name ?? "Branch",
                        Severity = GstValidationSeverity.Error,
                        ErrorCode = GstValidationErrorCode.TaxCalculationMismatch,
                        ErrorTitle = "Header vs Items Tax Discrepancy",
                        Description = $"Header tax is ₹{s.TotalTaxAmount:0.00}, but sum of line items tax is ₹{itemsTaxSum:0.00}.",
                        AffectedField = "TotalTaxAmount",
                        ExpectedValue = itemsTaxSum.ToString("0.00"),
                        ActualValue = s.TotalTaxAmount.ToString("0.00")
                    });
                }
            }

            // D1. Header Tax Component Mismatch (CGST + SGST + IGST != TotalTaxAmount)
            var headerComponentsSum = s.CgstAmount + s.SgstAmount + s.IgstAmount;
            if (Math.Abs(headerComponentsSum - s.TotalTaxAmount) > 0.05m)
            {
                findings.Add(new GstValidationFindingDto
                {
                    DocumentType = "Sale",
                    DocumentId = s.Id,
                    DocumentNumber = s.InvoiceNumber,
                    DocumentDate = s.InvoiceDate,
                    BranchName = s.Branch?.Name ?? "Branch",
                    Severity = GstValidationSeverity.Error,
                    ErrorCode = GstValidationErrorCode.TaxCalculationMismatch,
                    ErrorTitle = "Tax Breakdown Mismatch",
                    Description = $"Total tax is ₹{s.TotalTaxAmount:0.00}, but sum of CGST, SGST, IGST is ₹{headerComponentsSum:0.00}.",
                    AffectedField = "TotalTaxAmount",
                    ExpectedValue = headerComponentsSum.ToString("0.00"),
                    ActualValue = s.TotalTaxAmount.ToString("0.00")
                });
            }

            // E. Intra-State vs Inter-State Tax Type Mismatch
            if (isInterstate && (s.CgstAmount > 0 || s.SgstAmount > 0))
            {
                findings.Add(new GstValidationFindingDto
                {
                    DocumentType = "Sale",
                    DocumentId = s.Id,
                    DocumentNumber = s.InvoiceNumber,
                    DocumentDate = s.InvoiceDate,
                    BranchName = s.Branch?.Name ?? "Branch",
                    Severity = GstValidationSeverity.Error,
                    ErrorCode = GstValidationErrorCode.TaxTypeMismatch,
                    ErrorTitle = "Inter-State CGST/SGST Error",
                    Description = $"Inter-state supply to state '{custState}' has Central/State tax charged instead of IGST.",
                    AffectedField = "CgstAmount/SgstAmount",
                    ExpectedValue = "IGST only for inter-state supplies",
                    ActualValue = $"CGST: ₹{s.CgstAmount:0.00}, SGST: ₹{s.SgstAmount:0.00}"
                });
            }
            else if (!isInterstate && s.IgstAmount > 0)
            {
                findings.Add(new GstValidationFindingDto
                {
                    DocumentType = "Sale",
                    DocumentId = s.Id,
                    DocumentNumber = s.InvoiceNumber,
                    DocumentDate = s.InvoiceDate,
                    BranchName = s.Branch?.Name ?? "Branch",
                    Severity = GstValidationSeverity.Error,
                    ErrorCode = GstValidationErrorCode.TaxTypeMismatch,
                    ErrorTitle = "Intra-State IGST Error",
                    Description = $"Intra-state supply within state '{sellerState}' has IGST charged instead of CGST + SGST.",
                    AffectedField = "IgstAmount",
                    ExpectedValue = "CGST and SGST for intra-state supplies",
                    ActualValue = $"IGST: ₹{s.IgstAmount:0.00}"
                });
            }
        }

        // 2. Audit Supplier Invoices
        var suppInvoices = await _context.SupplierInvoices
            .Include(si => si.Supplier)
            .Include(si => si.Branch)
            .Where(si => si.CompanyId == companyId && si.Status == SupplierInvoiceStatus.Posted)
            .ToListAsync(cancellationToken);

        foreach (var inv in suppInvoices)
        {
            var suppGstin = inv.Supplier?.GSTIN;
            if (!string.IsNullOrWhiteSpace(suppGstin) && !IsValidGstinFormat(suppGstin))
            {
                findings.Add(new GstValidationFindingDto
                {
                    DocumentType = "SupplierInvoice",
                    DocumentId = inv.Id,
                    DocumentNumber = inv.SupplierInvoiceNumber,
                    DocumentDate = inv.InvoiceDate,
                    BranchName = inv.Branch?.Name ?? "Branch",
                    Severity = GstValidationSeverity.Error,
                    ErrorCode = GstValidationErrorCode.InvalidGstinFormat,
                    ErrorTitle = "Invalid Supplier GSTIN Format",
                    Description = $"Supplier '{inv.Supplier?.Name}' has invalid GSTIN '{suppGstin}'.",
                    AffectedField = "SupplierGstin",
                    ExpectedValue = "15-character statutory GSTIN",
                    ActualValue = suppGstin
                });
            }

            if (string.IsNullOrWhiteSpace(inv.SupplierInvoiceNumber))
            {
                findings.Add(new GstValidationFindingDto
                {
                    DocumentType = "SupplierInvoice",
                    DocumentId = inv.Id,
                    DocumentNumber = inv.InternalInvoiceNumber,
                    DocumentDate = inv.InvoiceDate,
                    BranchName = inv.Branch?.Name ?? "Branch",
                    Severity = GstValidationSeverity.Error,
                    ErrorCode = GstValidationErrorCode.MissingTaxBreakdown,
                    ErrorTitle = "Missing Supplier Original Invoice Number",
                    Description = "The vendor's tax invoice number is missing on this AP invoice record.",
                    AffectedField = "SupplierInvoiceNumber",
                    ExpectedValue = "Non-empty invoice number",
                    ActualValue = "Empty"
                });
            }
        }

        return new GstValidationExceptionReportDto
        {
            CompanyId = company.Id,
            CompanyName = company.LegalName,
            GSTIN = companyGstin,
            GeneratedAt = DateTime.UtcNow,
            TotalFindingsCount = findings.Count,
            ErrorCount = findings.Count(f => f.Severity == GstValidationSeverity.Error),
            WarningCount = findings.Count(f => f.Severity == GstValidationSeverity.Warning),
            Findings = findings.OrderBy(f => f.Severity).ThenBy(f => f.DocumentDate).ToList()
        };
    }

    // ==========================================
    // 5. EXPORT CSVs
    // ==========================================

    public async Task<byte[]> ExportSalesGstRegisterCsvAsync(
        GstSalesRegisterFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var register = await GetSalesGstRegisterAsync(request, cancellationToken);
        var sb = new StringBuilder();

        sb.AppendLine($"# GST Sales Tax Register (GSTR-1 Preparation) - {register.CompanyName} [GSTIN: {register.GSTIN}]");
        sb.AppendLine($"# Report Date: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC | State: {register.StateCode}");
        sb.AppendLine("# DISCLAIMER: This CSV is generated for accounting review and return preparation. It is not an automated JSON portal upload.");
        sb.AppendLine("Invoice Number,Invoice Date,Customer Name,Customer GSTIN,Customer State,Place of Supply,Document Type,Supply Type,HSN Code,Tax Rate %,Taxable Value,CGST,SGST,IGST,Cess,Total Tax,Invoice Total,Credit Note Ref,Branch");

        foreach (var r in register.Rows)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(r.InvoiceNumber),
                r.InvoiceDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                EscapeCsv(r.CustomerName),
                EscapeCsv(r.CustomerGstin ?? string.Empty),
                EscapeCsv(r.CustomerStateCode),
                EscapeCsv(r.PlaceOfSupply),
                EscapeCsv(r.DocumentType),
                EscapeCsv(r.SupplyTypeName),
                EscapeCsv(r.HsnCode ?? string.Empty),
                r.TaxRatePercentage.ToString("0.00", CultureInfo.InvariantCulture),
                r.TaxableValue.ToString("0.00", CultureInfo.InvariantCulture),
                r.CgstAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.SgstAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.IgstAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.CessAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.TotalTaxAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.InvoiceTotalValue.ToString("0.00", CultureInfo.InvariantCulture),
                EscapeCsv(r.CreditNoteReference ?? string.Empty),
                EscapeCsv(r.BranchName)
            ));
        }

        // Total row
        sb.AppendLine(string.Join(",",
            "TOTAL",
            "",
            "",
            "",
            "",
            "",
            "",
            "",
            "",
            "",
            register.TotalTaxableValue.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalCgst.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalSgst.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalIgst.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalCess.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalTax.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalInvoiceValue.ToString("0.00", CultureInfo.InvariantCulture),
            "",
            ""
        ));

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportPurchaseGstRegisterCsvAsync(
        GstPurchaseRegisterFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var register = await GetPurchaseGstRegisterAsync(request, cancellationToken);
        var sb = new StringBuilder();

        sb.AppendLine($"# GST Purchase Tax Register (GSTR-2B Workup) - {register.CompanyName} [GSTIN: {register.GSTIN}]");
        sb.AppendLine($"# Report Date: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC | State: {register.StateCode}");
        sb.AppendLine("# DISCLAIMER: This CSV is generated for purchase reconciliation and ITC eligibility review. It is not an automated JSON portal upload.");
        sb.AppendLine("Supplier Invoice No,Internal AP Invoice No,Invoice Date,Supplier Name,Supplier GSTIN,Supplier State,Place of Supply,Document Type,HSN Code,Tax Rate %,Taxable Value,Input CGST,Input SGST,Input IGST,Total Tax,Invoice Total,ITC Eligibility,Debit/Return Ref,Branch");

        foreach (var r in register.Rows)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(r.SupplierInvoiceNumber),
                EscapeCsv(r.InternalInvoiceNumber),
                r.InvoiceDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                EscapeCsv(r.SupplierName),
                EscapeCsv(r.SupplierGstin ?? string.Empty),
                EscapeCsv(r.SupplierStateCode),
                EscapeCsv(r.PlaceOfSupply),
                EscapeCsv(r.DocumentType),
                EscapeCsv(r.HsnCode ?? string.Empty),
                r.TaxRatePercentage.ToString("0.00", CultureInfo.InvariantCulture),
                r.TaxableValue.ToString("0.00", CultureInfo.InvariantCulture),
                r.CgstAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.SgstAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.IgstAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.TotalTaxAmount.ToString("0.00", CultureInfo.InvariantCulture),
                r.InvoiceTotalValue.ToString("0.00", CultureInfo.InvariantCulture),
                EscapeCsv(r.ItcEligibilityName),
                EscapeCsv(r.ReturnOrCreditNoteReference ?? string.Empty),
                EscapeCsv(r.BranchName)
            ));
        }

        // Total row
        sb.AppendLine(string.Join(",",
            "TOTAL",
            "",
            "",
            "",
            "",
            "",
            "",
            "",
            "",
            "",
            register.TotalTaxableValue.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalCgst.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalSgst.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalIgst.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalTax.ToString("0.00", CultureInfo.InvariantCulture),
            register.TotalInvoiceValue.ToString("0.00", CultureInfo.InvariantCulture),
            $"Eligible: {register.EligibleItcTotal:0.00}",
            "",
            ""
        ));

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportGstSummaryCsvAsync(
        Guid companyId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var summary = await GetComprehensiveGstSummaryAsync(companyId, fromDate, toDate, branchId, cancellationToken);
        var sb = new StringBuilder();

        sb.AppendLine($"# Comprehensive GST Summary & GSTR-3B Workup - {summary.CompanyName} [GSTIN: {summary.GSTIN}]");
        sb.AppendLine($"# Period: {summary.PeriodDescription}");
        sb.AppendLine($"# Notice: {summary.StatutoryDisclaimer}");
        sb.AppendLine();
        sb.AppendLine("SECTION,DESCRIPTION,TAXABLE VALUE,CGST,SGST,IGST,CESS,TOTAL TAX");

        sb.AppendLine($"1. Outward Supplies,Gross Taxable Sales,{summary.GrossSalesTaxable:0.00},{summary.GrossOutputCgst:0.00},{summary.GrossOutputSgst:0.00},{summary.GrossOutputIgst:0.00},{summary.GrossOutputCess:0.00},{summary.GrossOutputTotalTax:0.00}");
        sb.AppendLine($"1. Outward Supplies,Less: Sales Returns & Credit Notes,-{summary.SalesReturnsTaxable:0.00},-{summary.SalesReturnsCgst:0.00},-{summary.SalesReturnsSgst:0.00},-{summary.SalesReturnsIgst:0.00},0.00,-{(summary.SalesReturnsCgst + summary.SalesReturnsSgst + summary.SalesReturnsIgst):0.00}");
        sb.AppendLine($"1. Outward Supplies,Net Outward Tax Liability,{summary.NetOutwardTaxable:0.00},{summary.NetOutputCgst:0.00},{summary.NetOutputSgst:0.00},{summary.NetOutputIgst:0.00},{summary.GrossOutputCess:0.00},{summary.NetTotalOutputTax:0.00}");
        sb.AppendLine();

        sb.AppendLine($"2. Inward & ITC,Goods Inward (Purchases),{summary.GrossPurchasesTaxable:0.00},{summary.PurchasesInputCgst:0.00},{summary.PurchasesInputSgst:0.00},{summary.PurchasesInputIgst:0.00},0.00,{(summary.PurchasesInputCgst + summary.PurchasesInputSgst + summary.PurchasesInputIgst):0.00}");
        sb.AppendLine($"2. Inward & ITC,Services Inward (Claimable Operating Expenses),{summary.OperatingExpensesTaxable:0.00},{summary.ExpensesInputCgst:0.00},{summary.ExpensesInputSgst:0.00},{summary.ExpensesInputIgst:0.00},0.00,{(summary.ExpensesInputCgst + summary.ExpensesInputSgst + summary.ExpensesInputIgst):0.00}");
        sb.AppendLine($"2. Inward & ITC,Less: Purchase Returns & Debit Notes,-{summary.PurchaseReturnsTaxable:0.00},-{summary.PurchaseReturnsCgst:0.00},-{summary.PurchaseReturnsSgst:0.00},-{summary.PurchaseReturnsIgst:0.00},0.00,-{(summary.PurchaseReturnsCgst + summary.PurchaseReturnsSgst + summary.PurchaseReturnsIgst):0.00}");
        sb.AppendLine($"2. Inward & ITC,Net Eligible Input Tax Credit (ITC),-,{summary.TotalInputCgstAvailable:0.00},{summary.TotalInputSgstAvailable:0.00},{summary.TotalInputIgstAvailable:0.00},0.00,{summary.TotalItcAvailable:0.00}");
        sb.AppendLine();

        sb.AppendLine($"3. Workup,Indicative Net Payable (Output Tax - Available ITC),-,{summary.IndicativePayableCgst:0.00},{summary.IndicativePayableSgst:0.00},{summary.IndicativePayableIgst:0.00},0.00,{summary.IndicativeNetPayableTax:0.00}");
        sb.AppendLine();

        sb.AppendLine("HSN CODE,DESCRIPTION,UQC/QTY,TAXABLE VALUE,RATE %,CGST,SGST,IGST,TOTAL TAX");
        foreach (var h in summary.HsnSummaries)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(h.HsnCode),
                EscapeCsv(h.Description),
                h.Quantity.ToString("0.00", CultureInfo.InvariantCulture),
                h.TaxableAmount.ToString("0.00", CultureInfo.InvariantCulture),
                h.RatePercentage.ToString("0.00", CultureInfo.InvariantCulture),
                h.CgstAmount.ToString("0.00", CultureInfo.InvariantCulture),
                h.SgstAmount.ToString("0.00", CultureInfo.InvariantCulture),
                h.IgstAmount.ToString("0.00", CultureInfo.InvariantCulture),
                h.TotalTax.ToString("0.00", CultureInfo.InvariantCulture)
            ));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportValidationExceptionsCsvAsync(
        Guid companyId,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var validation = await ValidateGstComplianceAsync(companyId, fromDate, toDate, branchId, cancellationToken);
        var sb = new StringBuilder();

        sb.AppendLine($"# GST Compliance Validation & Exception Report - {validation.CompanyName} [GSTIN: {validation.GSTIN}]");
        sb.AppendLine($"# Generated: {validation.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC | Total Findings: {validation.TotalFindingsCount} (Errors: {validation.ErrorCount}, Warnings: {validation.WarningCount})");
        sb.AppendLine("Severity,Error Code,Error Title,Document Type,Document Number,Document Date,Branch,Affected Field,Expected Value,Actual Value,Description");

        foreach (var f in validation.Findings)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(f.SeverityName),
                EscapeCsv(f.ErrorCodeName),
                EscapeCsv(f.ErrorTitle),
                EscapeCsv(f.DocumentType),
                EscapeCsv(f.DocumentNumber),
                f.DocumentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                EscapeCsv(f.BranchName),
                EscapeCsv(f.AffectedField),
                EscapeCsv(f.ExpectedValue ?? string.Empty),
                EscapeCsv(f.ActualValue ?? string.Empty),
                EscapeCsv(f.Description)
            ));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    // ==========================================
    // HELPER METHODS
    // ==========================================

    public static bool IsValidGstinFormat(string? gstin)
    {
        if (string.IsNullOrWhiteSpace(gstin)) return false;
        var clean = gstin.Trim();
        return clean.Length == 15 && GstinRegex.IsMatch(clean);
    }

    private static string GetStateName(string stateCode)
    {
        return stateCode switch
        {
            "33" => "Tamil Nadu",
            "32" => "Kerala",
            "29" => "Karnataka",
            "36" => "Telangana",
            "37" => "Andhra Pradesh",
            "27" => "Maharashtra",
            "07" => "Delhi",
            _ => "Other State"
        };
    }

    private static string GetHsnDescription(string? hsn)
    {
        return hsn switch
        {
            "3208" => "Paints & Varnishes (Non-Aqueous)",
            "3209" => "Paints & Varnishes (Aqueous Medium)",
            "3214" => "Glaziers' Putty, Grafting Putty, Painters' Fillings",
            "3824" => "Prepared Additives for Cement, Mortars or Concretes",
            "9983" => "Other Professional, Technical and Business Services",
            _ => "Chemicals & Allied Products"
        };
    }

    private static string EscapeCsv(string field)
    {
        if (string.IsNullOrEmpty(field)) return "\"\"";
        if (field.Contains(",") || field.Contains("\"") || field.Contains("\n") || field.Contains("\r"))
        {
            return $"\"{field.Replace("\"", "\"\"")}\"";
        }
        return $"\"{field}\"";
    }
}
