using System.IO;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using AdityaPos.Api.Controllers;
using AdityaPos.Api.Middleware;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Banking;
using AdityaPos.Core.Entities.Expenses;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AdityaPos.Tests;

public class MockHostEnvironment : IHostEnvironment
{
    public string EnvironmentName { get; set; } = "Production";
    public string ApplicationName { get; set; } = "AdityaPos.Api";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public IFileProvider ContentRootFileProvider { get; set; } = null!;
}

public class MockCustomFormFile : IFormFile
{
    public string ContentType { get; set; } = "application/octet-stream";
    public string ContentDisposition { get; set; } = "";
    public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
    public long Length { get; set; }
    public string Name { get; set; } = "file";
    public string FileName { get; set; } = "test.xlsx";
    public void CopyTo(Stream target) { }
    public Task CopyToAsync(Stream target, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Stream OpenReadStream() => new MemoryStream();
}

public class SecurityAndHardeningTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _companyAId = Guid.NewGuid();
    private readonly Guid _companyBId = Guid.NewGuid();
    private readonly Guid _branchAId = Guid.NewGuid();
    private readonly Guid _branchBId = Guid.NewGuid();
    private readonly MockTenantService _tenantService;

    public SecurityAndHardeningTests()
    {
        _tenantService = new MockTenantService { TenantId = _tenantId };
    }

    private AppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new AppDbContext(options, _tenantService);
    }

    // =========================================================================
    // 1. CORRELATION ID MIDDLEWARE TESTS
    // =========================================================================

    [Fact]
    public async Task CorrelationIdMiddleware_GeneratesNewId_WhenHeaderMissing()
    {
        var middleware = new CorrelationIdMiddleware(
            innerContext => Task.CompletedTask,
            NullLogger<CorrelationIdMiddleware>.Instance);

        var context = new DefaultHttpContext();
        await middleware.InvokeAsync(context);

        Assert.True(context.Items.ContainsKey("CorrelationId"));
        var correlationId = context.Items["CorrelationId"]?.ToString();
        Assert.False(string.IsNullOrWhiteSpace(correlationId));
        Assert.True(Guid.TryParse(correlationId, out _));
    }

    [Fact]
    public async Task CorrelationIdMiddleware_PropagatesExistingId_WhenHeaderSupplied()
    {
        var middleware = new CorrelationIdMiddleware(
            innerContext => Task.CompletedTask,
            NullLogger<CorrelationIdMiddleware>.Instance);

        var expectedId = "custom-correlation-98765";
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Correlation-ID"] = expectedId;

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedId, context.Items["CorrelationId"]?.ToString());
    }

    [Fact]
    public async Task CorrelationIdMiddleware_FallsBackTo_X_Request_ID()
    {
        var middleware = new CorrelationIdMiddleware(
            innerContext => Task.CompletedTask,
            NullLogger<CorrelationIdMiddleware>.Instance);

        var expectedId = "request-trace-112233";
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Request-ID"] = expectedId;

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedId, context.Items["CorrelationId"]?.ToString());
    }

    // =========================================================================
    // 2. GLOBAL EXCEPTION MIDDLEWARE TESTS
    // =========================================================================

    [Fact]
    public async Task GlobalExceptionMiddleware_Maps_InvalidOperationException_To_400BadRequest()
    {
        var env = new MockHostEnvironment { EnvironmentName = "Production" };
        var middleware = new GlobalExceptionMiddleware(
            innerContext => throw new InvalidOperationException("Negative stock balance not permitted."),
            NullLogger<GlobalExceptionMiddleware>.Instance,
            env);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(400, context.Response.StatusCode);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.Contains("Negative stock balance not permitted.", json);
        Assert.Contains("correlationId", json);
    }

    [Fact]
    public async Task GlobalExceptionMiddleware_Maps_ArgumentException_To_400BadRequest()
    {
        var env = new MockHostEnvironment { EnvironmentName = "Production" };
        var middleware = new GlobalExceptionMiddleware(
            innerContext => throw new ArgumentException("Branch ID is required."),
            NullLogger<GlobalExceptionMiddleware>.Instance,
            env);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(400, context.Response.StatusCode);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.Contains("Branch ID is required.", json);
    }

    [Fact]
    public async Task GlobalExceptionMiddleware_Maps_KeyNotFoundException_To_404NotFound()
    {
        var env = new MockHostEnvironment { EnvironmentName = "Production" };
        var middleware = new GlobalExceptionMiddleware(
            innerContext => throw new KeyNotFoundException("Invoice 'INV-TSTP-9999' not found."),
            NullLogger<GlobalExceptionMiddleware>.Instance,
            env);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(404, context.Response.StatusCode);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(404, doc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Invoice 'INV-TSTP-9999' not found.", doc.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task GlobalExceptionMiddleware_Maps_UnauthorizedAccessException_To_403Forbidden()
    {
        var env = new MockHostEnvironment { EnvironmentName = "Production" };
        var middleware = new GlobalExceptionMiddleware(
            innerContext => throw new UnauthorizedAccessException("Cross-company access restricted."),
            NullLogger<GlobalExceptionMiddleware>.Instance,
            env);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(403, context.Response.StatusCode);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.Contains("Cross-company access restricted.", json);
    }

    [Fact]
    public async Task GlobalExceptionMiddleware_Sanitizes_500InternalServerError_In_Production()
    {
        var env = new MockHostEnvironment { EnvironmentName = "Production" };
        var sensitiveSqlException = new Exception("Postgres connection failure: host=internal-db-node1.corp user=dbadmin password=SuperSecretPassword123!");

        var middleware = new GlobalExceptionMiddleware(
            innerContext => throw sensitiveSqlException,
            NullLogger<GlobalExceptionMiddleware>.Instance,
            env);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(500, context.Response.StatusCode);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();

        // Must NOT leak database credentials or internal hostnames
        Assert.DoesNotContain("SuperSecretPassword123!", json);
        Assert.DoesNotContain("internal-db-node1.corp", json);
        Assert.DoesNotContain("dbadmin", json);

        // Must contain generic message and correlationId
        Assert.Contains("An unexpected error occurred. Please contact system support.", json);
        Assert.Contains("correlationId", json);
    }

    // =========================================================================
    // 3. FILE UPLOAD HARDENING & VALIDATION TESTS
    // =========================================================================

    [Fact]
    public async Task ImportsController_Upload_RejectsOversizedFiles_GreaterThan15MB()
    {
        using var context = CreateDbContext(Guid.NewGuid().ToString());
        var currentUserService = new MockCurrentUserService { TenantId = _tenantId, UserId = Guid.NewGuid() };
        var importService = new ExcelImportService(context, NullLogger<ExcelImportService>.Instance);
        var controller = new ImportsController(importService, currentUserService, context);

        var oversizedFile = new MockCustomFormFile
        {
            Length = 16 * 1024 * 1024, // 16 MB > 15 MB limit
            FileName = "large_products.xlsx"
        };

        var result = await controller.UploadFile(oversizedFile);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);

        var json = JsonSerializer.Serialize(badRequest.Value);
        Assert.Contains("File size exceeds the 15 MB limit.", json);
    }

    [Fact]
    public async Task ImportsController_Upload_RejectsDisallowedFileExtensions()
    {
        using var context = CreateDbContext(Guid.NewGuid().ToString());
        var currentUserService = new MockCurrentUserService { TenantId = _tenantId, UserId = Guid.NewGuid() };
        var importService = new ExcelImportService(context, NullLogger<ExcelImportService>.Instance);
        var controller = new ImportsController(importService, currentUserService, context);

        var invalidFile = new MockCustomFormFile
        {
            Length = 1024,
            FileName = "malicious_script.sh"
        };

        var result = await controller.UploadFile(invalidFile);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);

        var json = JsonSerializer.Serialize(badRequest.Value);
        Assert.Contains("Only .xlsx, .xls, and .csv files are supported.", json);
    }

    // =========================================================================
    // 4. CROSS-COMPANY & CROSS-BRANCH TENANT ISOLATION TESTS
    // =========================================================================

    [Fact]
    public async Task CrossCompany_SalesHistory_EnforcesStrictCompanyIsolation()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);

        var companyA = new Company { Id = _companyAId, TenantId = _tenantId, LegalName = "T.S. Tharun Paints", TradeName = "T.S. Tharun Paints", GSTIN = "33EXLPS0720R1ZW" };
        var companyB = new Company { Id = _companyBId, TenantId = _tenantId, LegalName = "UniTech Construction Chemicals", TradeName = "UniTech Construction Chemicals", GSTIN = "33EXLPS0720R2ZV" };

        var branchA = new Branch { Id = _branchAId, TenantId = _tenantId, CompanyId = _companyAId, Name = "TSTP-SKL", BranchCode = "TSTP-SKL", State = "Tamil Nadu", StateCode = "33" };
        var branchB = new Branch { Id = _branchBId, TenantId = _tenantId, CompanyId = _companyBId, Name = "UT-MDU", BranchCode = "UT-MDU", State = "Tamil Nadu", StateCode = "33" };

        context.Companies.AddRange(companyA, companyB);
        context.Branches.AddRange(branchA, branchB);

        var saleA = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchAId,
            InvoiceNumber = "INV-TSTP-001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 1000m,
            TotalTaxAmount = 180m,
            GrandTotal = 1180m,
            Status = SaleStatus.Completed
        };

        var saleB = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyBId,
            BranchId = _branchBId,
            InvoiceNumber = "INV-UT-001",
            InvoiceDate = DateTime.UtcNow,
            SubTotal = 2000m,
            TotalTaxAmount = 360m,
            GrandTotal = 2360m,
            Status = SaleStatus.Completed
        };

        context.Sales.AddRange(saleA, saleB);
        await context.SaveChangesAsync();

        var inventoryService = new InventoryService(context, _tenantService);
        var saleService = new SaleService(context, _tenantService, inventoryService);

        // Query sales specifically for Company A (T.S. Tharun Paints)
        var companyASales = await saleService.GetSalesHistoryAsync(
            branchId: null,
            fromDate: null,
            toDate: null,
            docType: null,
            status: null,
            search: null,
            companyId: _companyAId);

        Assert.Single(companyASales);
        Assert.Equal("INV-TSTP-001", companyASales[0].InvoiceNumber);
        Assert.Equal(_companyAId, companyASales[0].CompanyId);

        // Query sales specifically for Company B (UniTech Construction Chemicals)
        var companyBSales = await saleService.GetSalesHistoryAsync(
            branchId: null,
            fromDate: null,
            toDate: null,
            docType: null,
            status: null,
            search: null,
            companyId: _companyBId);

        Assert.Single(companyBSales);
        Assert.Equal("INV-UT-001", companyBSales[0].InvoiceNumber);
        Assert.Equal(_companyBId, companyBSales[0].CompanyId);
    }

    [Fact]
    public async Task CrossCompany_SupplierPayable_EnforcesStrictIsolation()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);

        var companyA = new Company { Id = _companyAId, TenantId = _tenantId, LegalName = "T.S. Tharun Paints", TradeName = "T.S. Tharun Paints", GSTIN = "33EXLPS0720R1ZW" };
        var companyB = new Company { Id = _companyBId, TenantId = _tenantId, LegalName = "UniTech Construction Chemicals", TradeName = "UniTech Construction Chemicals", GSTIN = "33EXLPS0720R2ZV" };

        var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = _tenantId, Name = "Asian Paints Ltd", GSTIN = "33AAACA0000A1Z5" };

        context.Companies.AddRange(companyA, companyB);
        context.Suppliers.Add(supplier);

        var invoiceA = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchAId,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "SUPP-INV-A-01",
            InvoiceDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            SubTotal = 50000m,
            GrandTotal = 50000m,
            PaidAmount = 0m,
            BalanceDue = 50000m,
            Status = SupplierInvoiceStatus.Posted
        };

        var invoiceB = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyBId,
            BranchId = _branchBId,
            SupplierId = supplier.Id,
            SupplierInvoiceNumber = "SUPP-INV-B-01",
            InvoiceDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            SubTotal = 75000m,
            GrandTotal = 75000m,
            PaidAmount = 0m,
            BalanceDue = 75000m,
            Status = SupplierInvoiceStatus.Posted
        };

        var ledgerA = new SupplierPayableLedger
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            SupplierId = supplier.Id,
            SupplierInvoiceId = invoiceA.Id,
            EntryDate = DateTime.UtcNow,
            EntryType = PayableEntryType.InvoiceCredit,
            ReferenceNumber = "SUPP-INV-A-01",
            CreditAmount = 50000m,
            DebitAmount = 0m,
            RunningBalance = 50000m
        };

        var ledgerB = new SupplierPayableLedger
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyBId,
            SupplierId = supplier.Id,
            SupplierInvoiceId = invoiceB.Id,
            EntryDate = DateTime.UtcNow,
            EntryType = PayableEntryType.InvoiceCredit,
            ReferenceNumber = "SUPP-INV-B-01",
            CreditAmount = 75000m,
            DebitAmount = 0m,
            RunningBalance = 75000m
        };

        context.SupplierInvoices.AddRange(invoiceA, invoiceB);
        context.SupplierPayableLedgers.AddRange(ledgerA, ledgerB);
        await context.SaveChangesAsync();

        var payableService = new SupplierPayableService(context, _tenantService);

        // Fetch supplier statement for Company A
        var statementA = await payableService.GetSupplierStatementAsync(new SupplierStatementRequest
        {
            CompanyId = _companyAId,
            SupplierId = supplier.Id,
            FromDate = DateTime.UtcNow.AddDays(-7),
            ToDate = DateTime.UtcNow.AddDays(7)
        });

        Assert.Single(statementA.Lines);
        Assert.Equal("SUPP-INV-A-01", statementA.Lines[0].DocumentNumber);

        // Fetch supplier statement for Company B
        var statementB = await payableService.GetSupplierStatementAsync(new SupplierStatementRequest
        {
            CompanyId = _companyBId,
            SupplierId = supplier.Id,
            FromDate = DateTime.UtcNow.AddDays(-7),
            ToDate = DateTime.UtcNow.AddDays(7)
        });

        Assert.Single(statementB.Lines);
        Assert.Equal("SUPP-INV-B-01", statementB.Lines[0].DocumentNumber);
    }

    [Fact]
    public async Task CrossBranch_DailyBranchClosing_EnforcesBranchIsolation()
    {
        var dbName = Guid.NewGuid().ToString();
        using var context = CreateDbContext(dbName);

        var company = new Company { Id = _companyAId, TenantId = _tenantId, LegalName = "T.S. Tharun Paints", TradeName = "T.S. Tharun Paints", GSTIN = "33EXLPS0720R1ZW" };
        var branchSKL = new Branch { Id = _branchAId, TenantId = _tenantId, CompanyId = _companyAId, Name = "TSTP-SKL", BranchCode = "TSTP-SKL", State = "Tamil Nadu", StateCode = "33" };
        var branchVLG = new Branch { Id = _branchBId, TenantId = _tenantId, CompanyId = _companyAId, Name = "TSTP-VLG", BranchCode = "TSTP-VLG", State = "Tamil Nadu", StateCode = "33" };

        context.Companies.Add(company);
        context.Branches.AddRange(branchSKL, branchVLG);

        var closingSKL = new DailyBranchClosing
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchAId,
            ClosingNumber = "DBC-SKL-001",
            ClosingDate = DateTime.UtcNow.Date,
            OpeningCash = 1000m,
            ExpectedClosingCash = 5000m,
            PhysicalCashCount = 5000m,
            Discrepancy = 0m,
            Status = DailyClosingStatus.Closed
        };

        var closingVLG = new DailyBranchClosing
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantId,
            CompanyId = _companyAId,
            BranchId = _branchBId,
            ClosingNumber = "DBC-VLG-001",
            ClosingDate = DateTime.UtcNow.Date,
            OpeningCash = 1500m,
            ExpectedClosingCash = 6000m,
            PhysicalCashCount = 6000m,
            Discrepancy = 0m,
            Status = DailyClosingStatus.Closed
        };

        context.DailyBranchClosings.AddRange(closingSKL, closingVLG);
        await context.SaveChangesAsync();

        var glService = new GeneralLedgerService(context, _tenantService);
        var service = new ExpenseAndCashService(context, _tenantService, glService);

        var historySKL = await service.GetDailyClosingsAsync(_companyAId, _branchAId);
        Assert.Single(historySKL);
        Assert.Equal("DBC-SKL-001", historySKL[0].ClosingNumber);
        Assert.Equal(_branchAId, historySKL[0].BranchId);

        var historyVLG = await service.GetDailyClosingsAsync(_companyAId, _branchBId);
        Assert.Single(historyVLG);
        Assert.Equal("DBC-VLG-001", historyVLG[0].ClosingNumber);
        Assert.Equal(_branchBId, historyVLG[0].BranchId);
    }

    // =========================================================================
    // 5. HEALTH CHECK SANITIZATION TEST
    // =========================================================================

    [Fact]
    public async Task HealthController_ReturnsSanitizedStatus_WithoutConnectionLeak()
    {
        using var context = CreateDbContext(Guid.NewGuid().ToString());
        var controller = new HealthController(context);

        var actionResult = await controller.GetHealth();
        var okResult = Assert.IsType<OkObjectResult>(actionResult);

        var json = JsonSerializer.Serialize(okResult.Value);
        Assert.Contains("\"status\":", json);
        Assert.Contains("\"service\":\"Aditya POS Web API\"", json);
        Assert.Contains("\"database\":", json);

        // Sensitive credentials or internal exception strings must never be present
        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("connString", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("postgrespassword", json);
    }
}
