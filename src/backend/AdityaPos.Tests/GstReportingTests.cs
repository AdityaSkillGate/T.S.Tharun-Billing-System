using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Expenses;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace AdityaPos.Tests;

public class GstReportingTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _companyAId = Guid.NewGuid(); // T.S. Tharun Paints (33EXLPS0720R1ZW)
    private readonly Guid _companyBId = Guid.NewGuid(); // UniTech Construction Chemicals (33EXLPS0720R2ZV)
    private readonly Guid _branchA1Id = Guid.NewGuid(); // TSTP-SKL
    private readonly Guid _branchA2Id = Guid.NewGuid(); // TSTP-VLG
    private readonly Guid _branchB1Id = Guid.NewGuid(); // UT-MDU
    private readonly Guid _userId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public GstReportingTests()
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

        var tenant = new Tenant
        {
            Id = _tenantId,
            Name = "T.S. Sermaraj Enterprises",
            Code = "SERMARAJ"
        };

        var companyA = new Company
        {
            Id = _companyAId,
            TenantId = _tenantId,
            LegalName = "T.S. Tharun Paints",
            TradeName = "T.S. Tharun Paints",
            GSTIN = "33EXLPS0720R1ZW",
            AddressLine1 = "823/3, Thiruvenkadam Road",
            City = "Sankarankovil",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "627756",
            Phone = "9750507565"
        };

        var companyB = new Company
        {
            Id = _companyBId,
            TenantId = _tenantId,
            LegalName = "UniTech Construction Chemicals",
            TradeName = "UniTech",
            GSTIN = "33EXLPS0720R2ZV",
            AddressLine1 = "Plot No. 84, Maahin Manzil",
            City = "Madurai",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "625020",
            Phone = "9487857565"
        };

        var branchA1 = new Branch
        {
            Id = _branchA1Id,
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchCode = "TSTP-SKL",
            Name = "Tharun Paints Sankarankovil Main",
            AddressLine1 = "823/3, Thiruvenkadam Road",
            City = "Sankarankovil",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "627756",
            Phone = "9750507565",
            IsActive = true,
            IsMainBranch = true
        };

        var branchA2 = new Branch
        {
            Id = _branchA2Id,
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchCode = "TSTP-VLG",
            Name = "Tharun Paints Vennilingapuram",
            AddressLine1 = "Vennilingapuram Road",
            City = "Sankarankovil",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "627756",
            Phone = "9750507565",
            IsActive = true
        };

        var branchB1 = new Branch
        {
            Id = _branchB1Id,
            TenantId = _tenantId,
            CompanyId = _companyBId,
            BranchCode = "UT-MDU",
            Name = "UniTech Madurai Central",
            AddressLine1 = "Plot No. 84, Maahin Manzil",
            City = "Madurai",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "625020",
            Phone = "9487857565",
            IsActive = true,
            IsMainBranch = true
        };

        var user = new User
        {
            Id = _userId,
            TenantId = _tenantId,
            Username = "admin@sermaraj.com",
            Email = "admin@sermaraj.com",
            FullName = "Admin User",
            IsActive = true
        };

        context.Tenants.Add(tenant);
        context.Companies.AddRange(companyA, companyB);
        context.Branches.AddRange(branchA1, branchA2, branchB1);
        context.Users.Add(user);
        context.SaveChanges();

        return context;
    }

    // =========================================================================
    // 1. SALES REGISTER TESTS (GSTR-1 WORKUP)
    // =========================================================================

    [Fact]
    public async Task SalesRegister_IsolatesCompanyGstin_AndFiltersCorrectly()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        // Sale for Company A
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "TSTP/SKL/2026/001",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = new DateTime(2026, 4, 10, 10, 0, 0, DateTimeKind.Utc),
            Status = SaleStatus.Completed,
            CustomerName = "Local Hardware",
            CustomerGstin = "33AAACH1234A1Z5",
            TaxableAmount = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            IgstAmount = 0m,
            TotalTaxAmount = 1800m,
            GrandTotal = 11800m
        });

        // Sale for Company B
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyBId,
            BranchId = _branchB1Id,
            InvoiceNumber = "UT/MDU/2026/001",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = new DateTime(2026, 4, 12, 10, 0, 0, DateTimeKind.Utc),
            Status = SaleStatus.Completed,
            CustomerName = "Madurai Construction",
            CustomerGstin = "33BBBCM5678B1Z6",
            TaxableAmount = 25000m,
            CgstAmount = 2250m,
            SgstAmount = 2250m,
            IgstAmount = 0m,
            TotalTaxAmount = 4500m,
            GrandTotal = 29500m
        });

        await context.SaveChangesAsync();

        // Query Company A
        var resultA = await service.GetSalesGstRegisterAsync(new GstSalesRegisterFilterRequest
        {
            CompanyId = _companyAId
        });

        Assert.Equal("33EXLPS0720R1ZW", resultA.GSTIN);
        Assert.Single(resultA.Rows);
        Assert.Equal("TSTP/SKL/2026/001", resultA.Rows[0].InvoiceNumber);
        Assert.Equal(10000m, resultA.TotalTaxableValue);
        Assert.Equal(1800m, resultA.TotalTax);

        // Query Company B
        var resultB = await service.GetSalesGstRegisterAsync(new GstSalesRegisterFilterRequest
        {
            CompanyId = _companyBId
        });

        Assert.Equal("33EXLPS0720R2ZV", resultB.GSTIN);
        Assert.Single(resultB.Rows);
        Assert.Equal("UT/MDU/2026/001", resultB.Rows[0].InvoiceNumber);
        Assert.Equal(25000m, resultB.TotalTaxableValue);
    }

    [Fact]
    public async Task SalesRegister_CategorizesB2B_B2CL_And_B2CS_Accurately()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        // 1. B2B: Registered Customer with GSTIN
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-B2B",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = DateTime.UtcNow,
            Status = SaleStatus.Completed,
            CustomerName = "Raja Builders",
            CustomerGstin = "33AAACH1234A1Z5",
            TaxableAmount = 50000m,
            CgstAmount = 4500m,
            SgstAmount = 4500m,
            GrandTotal = 59000m
        });

        // 2. B2CL: Unregistered, Interstate (State 32 - Kerala), Total Value > 2.5 Lakhs
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-B2CL",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = DateTime.UtcNow,
            Status = SaleStatus.Completed,
            CustomerName = "Kerala Resort Individual",
            CustomerGstin = null,
            TaxableAmount = 260000m,
            IgstAmount = 46800m,
            GrandTotal = 306800m // > 250,000
        });

        // 3. B2CS: Unregistered, Intrastate (State 33 - Tamil Nadu), Any Amount
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-B2CS-INTRA",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = DateTime.UtcNow,
            Status = SaleStatus.Completed,
            CustomerName = "Muthu Retail",
            CustomerGstin = null,
            TaxableAmount = 12000m,
            CgstAmount = 1080m,
            SgstAmount = 1080m,
            GrandTotal = 14160m
        });

        // 4. B2CS: Unregistered, Interstate (State 32), Small (<= 2.5 Lakhs)
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-B2CS-INTER",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = DateTime.UtcNow,
            Status = SaleStatus.Completed,
            CustomerName = "Kollam Painter",
            CustomerGstin = null,
            TaxableAmount = 40000m,
            IgstAmount = 7200m,
            GrandTotal = 47200m // <= 250,000
        });

        await context.SaveChangesAsync();

        var res = await service.GetSalesGstRegisterAsync(new GstSalesRegisterFilterRequest
        {
            CompanyId = _companyAId
        });

        Assert.Equal(4, res.Rows.Count);

        var rowB2b = res.Rows.First(r => r.InvoiceNumber == "INV-B2B");
        Assert.Equal(GstSupplyType.B2B, rowB2b.SupplyType);

        var rowB2cl = res.Rows.First(r => r.InvoiceNumber == "INV-B2CL");
        Assert.Equal(GstSupplyType.B2CL, rowB2cl.SupplyType);

        var rowB2csIntra = res.Rows.First(r => r.InvoiceNumber == "INV-B2CS-INTRA");
        Assert.Equal(GstSupplyType.B2CS, rowB2csIntra.SupplyType);

        var rowB2csInter = res.Rows.First(r => r.InvoiceNumber == "INV-B2CS-INTER");
        Assert.Equal(GstSupplyType.B2CS, rowB2csInter.SupplyType);
    }

    [Fact]
    public async Task SalesRegister_IncludesSalesReturnsAsCreditNotes()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        var originalSale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "TSTP/SKL/2026/0100",
            DocumentType = DocumentType.GstTaxInvoice,
            InvoiceDate = DateTime.UtcNow.AddDays(-2),
            Status = SaleStatus.Completed,
            CustomerName = "Karthik Paints",
            CustomerGstin = "33AAACH1234A1Z5",
            TaxableAmount = 20000m,
            CgstAmount = 1800m,
            SgstAmount = 1800m,
            GrandTotal = 23600m
        };

        var saleReturn = new SalesReturn
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchA1Id,
            OriginalSaleId = originalSale.Id,
            OriginalSale = originalSale,
            ReturnNumber = "CN-2026-001",
            ReturnDate = DateTime.UtcNow,
            RefundAmount = 5900m,
            Reason = "Damaged paint containers during delivery"
        };

        saleReturn.Items.Add(new SalesReturnItem
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SalesReturnId = saleReturn.Id,
            ProductVariantId = Guid.NewGuid(),
            ProductName = "Apex Exterior Emulsion",
            SKU = "APEX-20L",
            Quantity = 1m,
            UnitPrice = 5000m,
            RefundAmount = 5900m
        });

        context.Sales.Add(originalSale);
        context.SalesReturns.Add(saleReturn);
        await context.SaveChangesAsync();

        var res = await service.GetSalesGstRegisterAsync(new GstSalesRegisterFilterRequest
        {
            CompanyId = _companyAId
        });

        // Must contain both the original invoice and the credit note
        Assert.Equal(2, res.Rows.Count);

        var cnRow = res.Rows.FirstOrDefault(r => r.DocumentType == "Credit Note");
        Assert.NotNull(cnRow);
        Assert.Equal("CN-2026-001", cnRow!.InvoiceNumber);
        Assert.Equal("TSTP/SKL/2026/0100", cnRow.CreditNoteReference);
        Assert.Equal(GstSupplyType.CreditDebitNoteRegistered, cnRow.SupplyType);
        Assert.True(cnRow.InvoiceTotalValue < 0m); // Credit note net effect is negative
    }

    // =========================================================================
    // 2. PURCHASE REGISTER TESTS (GSTR-2B WORKUP)
    // =========================================================================

    [Fact]
    public async Task PurchaseRegister_DistinguishesSupplierInvoiceAndInternalApNumber()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Code = "SUP-ASIAN",
            Name = "Asian Paints Limited",
            GSTIN = "33AAACA4992R1ZE",
            State = "Tamil Nadu",
            OutstandingBalance = 118000m
        };

        var invoice = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Supplier = supplier,
            SupplierInvoiceNumber = "APL-BLR-998822", // Vendor's actual tax invoice number
            InternalInvoiceNumber = "PINV-2026-00045", // ERP internal AP tracking number
            InvoiceDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            TaxableAmount = 100000m,
            TaxAmount = 18000m,
            GrandTotal = 118000m,
            Status = SupplierInvoiceStatus.Posted
        };

        context.Suppliers.Add(supplier);
        context.SupplierInvoices.Add(invoice);
        await context.SaveChangesAsync();

        var res = await service.GetPurchaseGstRegisterAsync(new GstPurchaseRegisterFilterRequest
        {
            CompanyId = _companyAId
        });

        Assert.Single(res.Rows);
        var row = res.Rows[0];
        Assert.Equal("APL-BLR-998822", row.SupplierInvoiceNumber);
        Assert.Equal("PINV-2026-00045", row.InternalInvoiceNumber);
        Assert.Equal("Asian Paints Limited", row.SupplierName);
        Assert.Equal("33AAACA4992R1ZE", row.SupplierGstin);
        Assert.Equal(100000m, row.TaxableValue);
        Assert.Equal(18000m, row.TotalTaxAmount);
        Assert.Equal(ItcEligibility.Inputs, row.ItcEligibility);
    }

    [Fact]
    public async Task PurchaseRegister_IncludesClaimableExpenses_AsInputServices()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        var expenseCategory = new ExpenseCategory
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            CategoryName = "Electricity & Utilities",
            CategoryCode = "EXP-UTIL"
        };

        // 1. Claimable Expense Voucher
        var claimableExpense = new ExpenseVoucher
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            VoucherNumber = "EXP-2026-0001",
            ExpenseDate = DateTime.UtcNow,
            ExpenseCategoryId = expenseCategory.Id,
            ExpenseCategory = expenseCategory,
            Payee = "Tamil Nadu Electricity Board",
            Description = "Factory commercial power bill",
            TaxableAmount = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            IgstAmount = 0m,
            Amount = 11800m,
            IsGstClaimable = true,
            ReferenceNumber = "TNEB-EB-99128",
            Status = ExpenseStatus.Posted,
            CreatedByUserId = _userId
        };

        // 2. Non-Claimable Expense Voucher
        var nonClaimableExpense = new ExpenseVoucher
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            VoucherNumber = "EXP-2026-0002",
            ExpenseDate = DateTime.UtcNow,
            ExpenseCategoryId = expenseCategory.Id,
            ExpenseCategory = expenseCategory,
            Payee = "Anand Tea Stall",
            Description = "Staff tea",
            TaxableAmount = 500m,
            CgstAmount = 0m,
            SgstAmount = 0m,
            Amount = 500m,
            IsGstClaimable = false,
            Status = ExpenseStatus.Posted,
            CreatedByUserId = _userId
        };

        context.ExpenseCategories.Add(expenseCategory);
        context.ExpenseVouchers.AddRange(claimableExpense, nonClaimableExpense);
        await context.SaveChangesAsync();

        var res = await service.GetPurchaseGstRegisterAsync(new GstPurchaseRegisterFilterRequest
        {
            CompanyId = _companyAId
        });

        // Only the claimable expense should appear as Input Services in the inward tax register
        Assert.Single(res.Rows);
        var row = res.Rows[0];
        Assert.Equal("TNEB-EB-99128", row.SupplierInvoiceNumber);
        Assert.Equal("EXP-2026-0001", row.InternalInvoiceNumber);
        Assert.Equal("Tamil Nadu Electricity Board", row.SupplierName);
        Assert.Equal(ItcEligibility.InputServices, row.ItcEligibility);
        Assert.Equal(1800m, row.TotalTaxAmount);
    }

    [Fact]
    public async Task PurchaseRegister_IncludesPurchaseReturnsAsDebitNotes()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Code = "SUP-PIDILITE",
            Name = "Pidilite Industries Ltd",
            GSTIN = "33AAACP0123P1ZQ"
        };

        var invoice = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Supplier = supplier,
            SupplierInvoiceNumber = "PID-INV-1002",
            InternalInvoiceNumber = "PINV-00100",
            InvoiceDate = DateTime.UtcNow.AddDays(-5),
            TaxableAmount = 40000m,
            TaxAmount = 7200m,
            GrandTotal = 47200m,
            Status = SupplierInvoiceStatus.Posted
        };

        var purchaseReturn = new SupplierReturn
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Supplier = supplier,
            SupplierInvoiceId = invoice.Id,
            SupplierInvoice = invoice,
            ReturnNumber = "DN-2026-001",
            ReturnDate = DateTime.UtcNow,
            TotalAmount = 5900m,
            Reason = "Expired chemical drums returned to vendor",
            Status = SupplierReturnStatus.Dispatched
        };

        context.Suppliers.Add(supplier);
        context.SupplierInvoices.Add(invoice);
        context.SupplierReturns.Add(purchaseReturn);
        await context.SaveChangesAsync();

        var res = await service.GetPurchaseGstRegisterAsync(new GstPurchaseRegisterFilterRequest
        {
            CompanyId = _companyAId
        });

        Assert.Equal(2, res.Rows.Count);
        var dnRow = res.Rows.FirstOrDefault(r => r.DocumentType == "Debit Note");
        Assert.NotNull(dnRow);
        Assert.Equal("DN-2026-001", dnRow!.SupplierInvoiceNumber);
        Assert.Equal("PID-INV-1002", dnRow.ReturnOrCreditNoteReference);
        Assert.True(dnRow.InvoiceTotalValue < 0m); // Debit note net effect is negative
    }

    // =========================================================================
    // 3. GSTR-3B COMPREHENSIVE SUMMARY & HSN SUMMARY TESTS
    // =========================================================================

    [Fact]
    public async Task ComprehensiveSummary_CalculatesNetOutwardAndAvailableItc()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        // Outward: Sales = 100,000 + 18,000 tax
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "S-01",
            Status = SaleStatus.Completed,
            TaxableAmount = 100000m,
            CgstAmount = 9000m,
            SgstAmount = 9000m,
            TotalTaxAmount = 18000m,
            GrandTotal = 118000m
        });

        // Inward: Supplier Purchase = 60,000 + 10,800 tax
        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Code = "SUP-01",
            Name = "Raw Materials Corp",
            GSTIN = "33AAACR1234R1Z1"
        };
        context.Suppliers.Add(supplier);

        context.SupplierInvoices.Add(new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Supplier = supplier,
            SupplierInvoiceNumber = "SUP-BILL-1",
            InternalInvoiceNumber = "PINV-1",
            TaxableAmount = 60000m,
            TaxAmount = 10800m,
            GrandTotal = 70800m,
            Status = SupplierInvoiceStatus.Posted
        });

        await context.SaveChangesAsync();

        var summary = await service.GetComprehensiveGstSummaryAsync(
            _companyAId,
            fromDate: null,
            toDate: null,
            branchId: null);

        Assert.Equal("33EXLPS0720R1ZW", summary.GSTIN);
        Assert.Equal("T.S. Tharun Paints", summary.CompanyName);

        // Outward verification
        Assert.Equal(100000m, summary.NetOutwardTaxable);
        Assert.Equal(18000m, summary.NetTotalOutputTax);

        // Inward verification
        Assert.Equal(60000m, summary.GrossPurchasesTaxable);
        Assert.Equal(10800m, summary.TotalItcAvailable);

        // Net tax payable: 18000 - 10800 = 7200
        Assert.Equal(7200m, summary.IndicativeNetPayableTax);

        // Verify Statutory Disclaimer is present
        Assert.False(string.IsNullOrWhiteSpace(summary.StatutoryDisclaimer));
        Assert.Contains("Chartered Accountant", summary.StatutoryDisclaimer);
    }

    [Fact]
    public async Task ComprehensiveSummary_SegregatesIntrastateVsInterstateTax()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        // Intrastate: CGST 4,500, SGST 4,500
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INTRA-01",
            Status = SaleStatus.Completed,
            TaxableAmount = 50000m,
            CgstAmount = 4500m,
            SgstAmount = 4500m,
            IgstAmount = 0m,
            TotalTaxAmount = 9000m,
            GrandTotal = 59000m
        });

        // Interstate: IGST 18,000
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INTER-01",
            Status = SaleStatus.Completed,
            TaxableAmount = 100000m,
            CgstAmount = 0m,
            SgstAmount = 0m,
            IgstAmount = 18000m,
            TotalTaxAmount = 18000m,
            GrandTotal = 118000m
        });

        await context.SaveChangesAsync();

        var summary = await service.GetComprehensiveGstSummaryAsync(_companyAId);

        Assert.Equal(4500m, summary.NetOutputCgst);
        Assert.Equal(4500m, summary.NetOutputSgst);
        Assert.Equal(18000m, summary.NetOutputIgst);
        Assert.Equal(27000m, summary.NetTotalOutputTax);
    }

    [Fact]
    public async Task ComprehensiveSummary_AggregatesHsnSummaryCorrectly()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "HSN-TEST-01",
            Status = SaleStatus.Completed,
            TaxableAmount = 30000m,
            TotalTaxAmount = 5400m,
            GrandTotal = 35400m
        };

        // Two items with HSN 3208
        sale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            ProductVariantId = Guid.NewGuid(),
            ProductName = "Enamel Paint Red",
            HsnCode = "3208",
            Quantity = 2m,
            TaxableAmount = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            TotalTaxAmount = 1800m
        });

        sale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            ProductVariantId = Guid.NewGuid(),
            ProductName = "Enamel Paint Blue",
            HsnCode = "3208",
            Quantity = 2m,
            TaxableAmount = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            TotalTaxAmount = 1800m
        });

        // One item with HSN 3209
        sale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            ProductVariantId = Guid.NewGuid(),
            ProductName = "Water Primer",
            HsnCode = "3209",
            Quantity = 1m,
            TaxableAmount = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            TotalTaxAmount = 1800m
        });

        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var summary = await service.GetComprehensiveGstSummaryAsync(_companyAId);

        Assert.Equal(2, summary.HsnSummaries.Count);

        var hsn3208 = summary.HsnSummaries.First(h => h.HsnCode == "3208");
        Assert.Equal(4m, hsn3208.Quantity);
        Assert.Equal(20000m, hsn3208.TaxableAmount);
        Assert.Equal(3600m, hsn3208.TotalTax);

        var hsn3209 = summary.HsnSummaries.First(h => h.HsnCode == "3209");
        Assert.Equal(1m, hsn3209.Quantity);
        Assert.Equal(10000m, hsn3209.TaxableAmount);
        Assert.Equal(1800m, hsn3209.TotalTax);
    }

    // =========================================================================
    // 4. VALIDATION & EXCEPTION AUDIT ENGINE TESTS
    // =========================================================================

    [Fact]
    public async Task ValidationReport_DetectsInvalidGstinFormat()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        // Sale with malformed customer GSTIN (13 characters instead of 15)
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-BAD-GSTIN",
            Status = SaleStatus.Completed,
            CustomerName = "Bad GSTIN Client",
            CustomerGstin = "33INVALIDGSTIN", // Invalid format
            TaxableAmount = 1000m,
            CgstAmount = 90m,
            SgstAmount = 90m,
            GrandTotal = 1180m
        });

        await context.SaveChangesAsync();

        var audit = await service.ValidateGstComplianceAsync(_companyAId);

        var finding = audit.Findings.FirstOrDefault(f => f.ErrorCode == GstValidationErrorCode.InvalidGstinFormat);
        Assert.NotNull(finding);
        Assert.Equal(GstValidationSeverity.Error, finding!.Severity);
        Assert.Equal("INV-BAD-GSTIN", finding.DocumentNumber);
    }

    [Fact]
    public async Task ValidationReport_DetectsMissingHsnCode()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-NO-HSN",
            Status = SaleStatus.Completed,
            TaxableAmount = 2000m,
            CgstAmount = 180m,
            SgstAmount = 180m,
            GrandTotal = 2360m
        };

        sale.Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            SaleId = sale.Id,
            ProductVariantId = Guid.NewGuid(),
            ProductName = "Generic Thinner",
            HsnCode = null, // Missing HSN
            TaxableAmount = 2000m,
            CgstAmount = 180m,
            SgstAmount = 180m,
            TotalTaxAmount = 360m
        });

        context.Sales.Add(sale);
        await context.SaveChangesAsync();

        var audit = await service.ValidateGstComplianceAsync(_companyAId);

        var finding = audit.Findings.FirstOrDefault(f => f.ErrorCode == GstValidationErrorCode.MissingHsnSacCode);
        Assert.NotNull(finding);
        Assert.Equal("INV-NO-HSN", finding!.DocumentNumber);
    }

    [Fact]
    public async Task ValidationReport_DetectsCrossCompanyGstinMismatch()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        // Sale is assigned to Company A, but SellerGstin in snapshot is Company B's GSTIN
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-CROSS-GSTIN",
            Status = SaleStatus.Completed,
            SellerGstin = "33EXLPS0720R2ZV", // UniTech GSTIN on Tharun Paints invoice
            CustomerName = "Test Client",
            TaxableAmount = 5000m,
            CgstAmount = 450m,
            SgstAmount = 450m,
            GrandTotal = 5900m
        });

        await context.SaveChangesAsync();

        var audit = await service.ValidateGstComplianceAsync(_companyAId);

        var finding = audit.Findings.FirstOrDefault(f => f.ErrorCode == GstValidationErrorCode.CrossCompanyGstinMismatch);
        Assert.NotNull(finding);
        Assert.Equal(GstValidationSeverity.Error, finding!.Severity);
    }

    [Fact]
    public async Task ValidationReport_DetectsDuplicateInvoiceNumber()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        // Two sales in Company A with exact same invoice number
        context.Sales.AddRange(
            new Sale
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                CompanyId = _companyAId,
                BranchId = _branchA1Id,
                InvoiceNumber = "INV-DUP-999",
                Status = SaleStatus.Completed,
                TaxableAmount = 1000m,
                CgstAmount = 90m,
                SgstAmount = 90m,
                GrandTotal = 1180m
            },
            new Sale
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                CompanyId = _companyAId,
                BranchId = _branchA2Id,
                InvoiceNumber = "INV-DUP-999", // Duplicate
                Status = SaleStatus.Completed,
                TaxableAmount = 2000m,
                CgstAmount = 180m,
                SgstAmount = 180m,
                GrandTotal = 2360m
            }
        );

        await context.SaveChangesAsync();

        var audit = await service.ValidateGstComplianceAsync(_companyAId);

        var finding = audit.Findings.FirstOrDefault(f => f.ErrorCode == GstValidationErrorCode.DuplicateInvoiceNumber);
        Assert.NotNull(finding);
        Assert.Equal(GstValidationSeverity.Error, finding!.Severity);
        Assert.Equal("INV-DUP-999", finding.DocumentNumber);
    }

    [Fact]
    public async Task ValidationReport_DetectsTaxCalculationMismatch()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        // Header TotalTaxAmount = 2000, but CGST (900) + SGST (900) + IGST (0) = 1800 (Difference of 200)
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "INV-TAX-MISMATCH",
            Status = SaleStatus.Completed,
            TaxableAmount = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            IgstAmount = 0m,
            TotalTaxAmount = 2000m, // Discrepancy with Cgst + Sgst
            GrandTotal = 12000m
        });

        await context.SaveChangesAsync();

        var audit = await service.ValidateGstComplianceAsync(_companyAId);

        var finding = audit.Findings.FirstOrDefault(f => f.ErrorCode == GstValidationErrorCode.TaxCalculationMismatch);
        Assert.NotNull(finding);
        Assert.Equal("INV-TAX-MISMATCH", finding!.DocumentNumber);
    }

    // =========================================================================
    // 5. CSV EXPORT & STATUTORY DISCLAIMER TESTS
    // =========================================================================

    [Fact]
    public async Task ExportSalesCsv_FormatsNumbersToTwoDecimals_AndIncludesDisclaimer()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "TSTP/SKL/EXP-01",
            Status = SaleStatus.Completed,
            CustomerName = "Madurai Painter",
            TaxableAmount = 1234.567m,
            CgstAmount = 111.11m,
            SgstAmount = 111.11m,
            TotalTaxAmount = 222.22m,
            GrandTotal = 1456.787m
        });

        await context.SaveChangesAsync();

        var bytes = await service.ExportSalesGstRegisterCsvAsync(new GstSalesRegisterFilterRequest
        {
            CompanyId = _companyAId
        });

        Assert.NotEmpty(bytes);
        var csv = Encoding.UTF8.GetString(bytes);

        // Disclaimer verification
        Assert.Contains("DISCLAIMER:", csv);
        Assert.Contains("accounting review and return preparation", csv);

        // Header verification
        Assert.Contains("Invoice Number,Invoice Date,Customer Name", csv);

        // Number format check: exactly two decimals (1234.57)
        Assert.Contains("1234.57", csv);
    }

    [Fact]
    public async Task ExportPurchaseCsv_PreservesPrecision_AndDistinguishesInvoiceNumbers()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            Code = "SUP-CHEM",
            Name = "Chemical Suppliers India",
            GSTIN = "33AAACC1234C1Z9"
        };
        context.Suppliers.Add(supplier);

        context.SupplierInvoices.Add(new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            SupplierId = supplier.Id,
            Supplier = supplier,
            SupplierInvoiceNumber = "SUP-BILL-777",
            InternalInvoiceNumber = "PINV-999",
            TaxableAmount = 50000m,
            TaxAmount = 9000m,
            GrandTotal = 59000m,
            Status = SupplierInvoiceStatus.Posted
        });

        await context.SaveChangesAsync();

        var bytes = await service.ExportPurchaseGstRegisterCsvAsync(new GstPurchaseRegisterFilterRequest
        {
            CompanyId = _companyAId
        });

        var csv = Encoding.UTF8.GetString(bytes);

        Assert.Contains("Supplier Invoice No,Internal AP Invoice No", csv);
        Assert.Contains("SUP-BILL-777", csv);
        Assert.Contains("PINV-999", csv);
        Assert.Contains("50000.00", csv);
    }

    [Fact]
    public async Task ExportSummaryCsv_IncludesOutwardInwardAndHsnTables()
    {
        using var context = CreateDbContext();
        var service = new GstReportingService(context, _tenantService);

        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "SUM-EXP-01",
            Status = SaleStatus.Completed,
            TaxableAmount = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            TotalTaxAmount = 1800m,
            GrandTotal = 11800m
        });

        await context.SaveChangesAsync();

        var bytes = await service.ExportGstSummaryCsvAsync(_companyAId);
        var csv = Encoding.UTF8.GetString(bytes);

        Assert.Contains("Comprehensive GST Summary & GSTR-3B Workup", csv);
        Assert.Contains("Outward Supplies", csv);
        Assert.Contains("Inward & ITC", csv);
        Assert.Contains("HSN CODE", csv);
        Assert.Contains("Notice:", csv);
    }

    // =========================================================================
    // 6. FINANCIAL RECONCILIATION ENGINE INTEGRATION (AUDIT ENGINE)
    // =========================================================================

    [Fact]
    public async Task ReconciliationService_AuditsGstTaxCompliance_PassesWhenValid()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);

        // Add valid sale with matching tax breakdown
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "REC-SALE-01",
            Status = SaleStatus.Completed,
            CustomerName = "Karthik Retail",
            TaxableAmount = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            IgstAmount = 0m,
            TotalTaxAmount = 1800m,
            GrandTotal = 11800m
        });

        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            Scope = ReconciliationScope.GstTaxCompliance,
            CompanyId = _companyAId
        });

        Assert.NotNull(run);
        Assert.Equal(ReconciliationRunStatus.Completed, run.Status);
        Assert.Equal(0, run.FailedChecks);
        Assert.Equal(0m, run.TotalFinancialDiscrepancy);

        var results = await recService.GetReconciliationResultsAsync(run.Id);
        var salesTaxResult = results.FirstOrDefault(r => r.Category == ReconciliationCategory.GstSalesTax);
        Assert.NotNull(salesTaxResult);
        Assert.Equal(ReconciliationStatus.Passed, salesTaxResult!.Status);
        Assert.Equal(1800m, salesTaxResult.ActualValue);
    }

    [Fact]
    public async Task ReconciliationService_AuditsGstTaxCompliance_DetectsDiscrepanciesWhenTaxMismatched()
    {
        using var context = CreateDbContext();
        var recService = new ReconciliationService(context, _tenantService);

        // Add sale with broken tax sum (TotalTaxAmount = 2500, but components = 1800)
        context.Sales.Add(new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchA1Id,
            InvoiceNumber = "REC-BROKEN-01",
            Status = SaleStatus.Completed,
            CustomerName = "Faulty Invoice Customer",
            TaxableAmount = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            IgstAmount = 0m,
            TotalTaxAmount = 2500m, // Discrepancy of 700!
            GrandTotal = 12500m
        });

        await context.SaveChangesAsync();

        var run = await recService.ExecuteReconciliationRunAsync(new StartReconciliationRequest
        {
            Scope = ReconciliationScope.GstTaxCompliance,
            CompanyId = _companyAId
        });

        Assert.NotNull(run);
        Assert.Equal(ReconciliationRunStatus.Completed, run.Status);
        Assert.True(run.FailedChecks >= 1);

        var results = await recService.GetReconciliationResultsAsync(run.Id);
        var salesTaxResult = results.FirstOrDefault(r => r.Category == ReconciliationCategory.GstSalesTax);
        Assert.NotNull(salesTaxResult);
        Assert.Equal(ReconciliationStatus.DiscrepancyDetected, salesTaxResult!.Status);
        Assert.Equal(700m, salesTaxResult.Discrepancy);
    }
}
