using System.Text.Json;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Audit;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Core.Interfaces.Repositories;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class SaleService : ISaleService, IBillingService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;
    private readonly IInventoryService _inventoryService;
    private readonly ISaleRepository _saleRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyBranchAuthorizationService? _authService;
    private readonly IFeatureAccessService? _featureAccessService;

    // Full DI Constructor supporting the Repository Pattern
    public SaleService(
        AppDbContext context,
        ICurrentTenantService currentTenantService,
        IInventoryService inventoryService,
        ISaleRepository saleRepository,
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork,
        ICompanyBranchAuthorizationService? authService = null,
        IFeatureAccessService? featureAccessService = null)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _currentTenantService = currentTenantService ?? throw new ArgumentNullException(nameof(currentTenantService));
        _inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
        _saleRepository = saleRepository ?? throw new ArgumentNullException(nameof(saleRepository));
        _customerRepository = customerRepository ?? throw new ArgumentNullException(nameof(customerRepository));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _authService = authService;
        _featureAccessService = featureAccessService;
    }

    // Backward-compatible constructor for unit tests
    public SaleService(
        AppDbContext context,
        ICurrentTenantService currentTenantService,
        IInventoryService inventoryService)
        : this(
            context,
            currentTenantService,
            inventoryService,
            new SaleRepository(context),
            new CustomerRepository(context),
            new UnitOfWork(context))
    {
    }

    private Guid RequireTenantId()
    {
        return _currentTenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context is required for sales operations.");
    }

    // ==========================================
    // CHECKOUT / COMPLETE SALE
    // ==========================================

    public Task<SaleDto> CreateSaleAsync(
        CheckoutSaleRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return CheckoutSaleAsync(request, userId, cancellationToken);
    }

    public async Task<SaleDto> CheckoutSaleAsync(
        CheckoutSaleRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (request.Items == null || !request.Items.Any())
            throw new ArgumentException("Sale must contain at least one item.", nameof(request.Items));

        var tenantId = RequireTenantId();

        var branch = await _context.Branches
            .FirstOrDefaultAsync(b => b.Id == request.BranchId, cancellationToken)
            ?? throw new KeyNotFoundException($"Branch {request.BranchId} not found.");

        if (branch.CompanyId != Guid.Empty && branch.Company == null)
        {
            branch.Company = await _context.Companies
                .FirstOrDefaultAsync(c => c.Id == branch.CompanyId, cancellationToken);
        }

        Customer? customer = null;
        if (request.CustomerId.HasValue)
        {
            customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value, cancellationToken);
        }

        // Fetch tax configuration for tenant
        var taxSetting = await _context.TenantTaxSettings
            .FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);

        var taxInclusive = taxSetting?.IsTaxInclusivePricing ?? true;

        // Determine if interstate sale (IGST vs CGST/SGST)
        bool isInterState = BillingCalculationEngine.ResolveIsInterState(
            customer?.State,
            customer?.GSTIN ?? request.CustomerGstin,
            branch.State,
            branch.StateCode,
            branch.Company?.StateCode);

        // 1. Pre-process line items and execute unified GST calculation engine
        var lineInputs = new List<BillingLineInput>(request.Items.Count);
        foreach (var itemReq in request.Items)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.Unit)
                .Include(v => v.TaxRate)
                .FirstOrDefaultAsync(v => v.Id == itemReq.ProductVariantId, cancellationToken)
                ?? throw new KeyNotFoundException($"Product variant {itemReq.ProductVariantId} not found.");

            lineInputs.Add(new BillingLineInput
            {
                Variant = variant,
                Quantity = itemReq.Quantity,
                UnitPrice = itemReq.UnitPrice,
                DiscountPercentage = itemReq.DiscountPercentage,
                DiscountAmount = itemReq.DiscountAmount
            });
        }

        var calc = BillingCalculationEngine.Calculate(
            lineInputs,
            request.DocumentType,
            taxInclusive,
            isInterState,
            request.BillDiscountPercentage,
            request.BillDiscountAmount);

        // Wrap execution in an explicit database transaction for full ACID atomicity
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            // Generate next sequence invoice number with branch-specific sequence and prefix
            var invoiceNumber = await GenerateNextInvoiceNumberAsync(tenantId, branch, request.DocumentType, cancellationToken);

            var resolvedCounterId = request.CounterId;
            if (!resolvedCounterId.HasValue || resolvedCounterId.Value == Guid.Empty)
            {
                resolvedCounterId = await _context.Counters
                    .Where(c => c.BranchId == request.BranchId && c.IsActive)
                    .OrderBy(c => c.CounterCode)
                    .Select(c => (Guid?)c.Id)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            var sale = new Sale
            {
                TenantId = tenantId,
                CompanyId = branch.CompanyId,
                BranchId = request.BranchId,
                CounterId = resolvedCounterId,
                UserId = userId,
                CustomerId = customer?.Id,
                InvoiceNumber = invoiceNumber,
                DocumentType = request.DocumentType,
                InvoiceDate = DateTime.UtcNow,
                Status = SaleStatus.Completed,

                // Seller Snapshot: Company / Main Branch Head Office details (displayed next to logo)
                SellerLegalName = branch.Company?.LegalName,
                SellerTradeName = branch.Company?.TradeName,
                SellerGstin = branch.Company?.GSTIN,
                SellerAddress = branch.Company != null && !string.IsNullOrWhiteSpace(branch.Company.AddressLine1)
                    ? string.Join(", ", new[] { branch.Company.AddressLine1, branch.Company.AddressLine2, branch.Company.City, branch.Company.State, branch.Company.Pincode }.Where(x => !string.IsNullOrWhiteSpace(x)))
                    : string.Join(", ", new[] { branch.AddressLine1, branch.AddressLine2, branch.City, branch.Pincode }.Where(x => !string.IsNullOrWhiteSpace(x))),
                SellerCity = branch.Company?.City ?? branch.City,
                SellerState = branch.Company?.State ?? branch.State ?? "Tamil Nadu",
                SellerStateCode = branch.Company?.StateCode ?? branch.StateCode ?? "33",
                SellerPhone = branch.Company?.Phone ?? branch.Phone,
                SellerEmail = branch.Company?.Email ?? branch.Email,

                CustomerName = customer?.Name ?? (string.IsNullOrWhiteSpace(request.CustomerName) ? "Walk-in Customer" : request.CustomerName.Trim()),
                CustomerLegalName = customer?.LegalName ?? request.CustomerLegalName?.Trim(),
                CustomerTradeName = customer?.TradeName ?? request.CustomerTradeName?.Trim(),
                CustomerPhone = customer?.Phone ?? request.CustomerPhone?.Trim(),
                CustomerGstin = customer?.GSTIN ?? request.CustomerGstin?.Trim()?.ToUpper(),
                CustomerAddress = !string.IsNullOrWhiteSpace(request.CustomerBillingAddress)
                    ? request.CustomerBillingAddress.Trim()
                    : (customer?.Address ?? request.CustomerAddress?.Trim()),
                CustomerBillingAddress = !string.IsNullOrWhiteSpace(request.CustomerBillingAddress)
                    ? request.CustomerBillingAddress.Trim()
                    : (customer?.Address ?? customer?.RegisteredAddress ?? request.CustomerAddress?.Trim()),
                CustomerDeliveryAddress = !string.IsNullOrWhiteSpace(request.CustomerDeliveryAddress)
                    ? request.CustomerDeliveryAddress.Trim()
                    : (!string.IsNullOrWhiteSpace(customer?.DeliveryAddress)
                        ? customer.DeliveryAddress
                        : (!string.IsNullOrWhiteSpace(request.CustomerBillingAddress)
                            ? request.CustomerBillingAddress.Trim()
                            : (customer?.Address ?? customer?.RegisteredAddress ?? request.CustomerAddress?.Trim()))),
                CustomerVerificationStatusSnapshot = !string.IsNullOrWhiteSpace(request.CustomerVerificationStatusSnapshot)
                    ? request.CustomerVerificationStatusSnapshot
                    : (customer != null ? GstinVerificationService.FormatVerificationStatusLabel(customer.VerificationStatus) : null),
                PrimaryPaymentMethod = request.PrimaryPaymentMethod,
                Notes = request.Notes,
                EWayBillNumber = string.IsNullOrWhiteSpace(request.EWayBillNumber) ? null : request.EWayBillNumber.Trim(),
                VehicleDetails = string.IsNullOrWhiteSpace(request.VehicleDetails) ? null : request.VehicleDetails.Trim(),

                SubTotal = calc.SubTotal,
                ItemDiscountTotal = calc.ItemDiscountTotal,
                BillDiscountPercentage = calc.BillDiscountPercentage,
                BillDiscountAmount = calc.BillDiscountAmount,
                TotalDiscountAmount = calc.TotalDiscountAmount,
                TaxableAmount = calc.TaxableAmount,
                CgstAmount = calc.CgstAmount,
                SgstAmount = calc.SgstAmount,
                IgstAmount = calc.IgstAmount,
                TotalTaxAmount = calc.TotalTaxAmount,
                RoundOffAmount = calc.RoundOffAmount,
                GrandTotal = calc.GrandTotal
            };

            foreach (var line in calc.Lines)
            {
                sale.Items.Add(new SaleItem
                {
                    TenantId = tenantId,
                    ProductVariantId = line.Variant.Id,
                    ProductName = line.Variant.Product?.Name ?? string.Empty,
                    VariantName = line.Variant.VariantName,
                    SKU = line.Variant.SKU,
                    Barcode = line.Variant.PrimaryBarcode,
                    HsnCode = line.Variant.Product?.HsnCode,
                    UnitName = line.Variant.Unit?.Name ?? "Units",
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    UnitCost = line.Variant.PurchasePrice,
                    DiscountPercentage = line.DiscountPercentage,
                    DiscountAmount = line.ItemDiscount,
                    TaxRateId = line.Variant.TaxRateId,
                    TaxRatePercentage = line.RatePercentage,
                    CgstPercentage = line.CgstRate,
                    SgstPercentage = line.SgstRate,
                    IgstPercentage = line.IgstRate,
                    TaxableAmount = line.TaxableAmount,
                    CgstAmount = line.CgstAmount,
                    SgstAmount = line.SgstAmount,
                    IgstAmount = line.IgstAmount,
                    TotalTaxAmount = line.TotalTaxAmount,
                    LineTotal = line.LineTotal
                });

                // UNIFIED INVENTORY ENGINE: Deduct stock from BranchStock & record StockTransaction
                var txType = request.DocumentType == DocumentType.GstTaxInvoice
                    ? StockTransactionType.SaleGst
                    : StockTransactionType.SaleNonGst;

                await _inventoryService.StockOutAsync(
                    request.BranchId,
                    line.Variant.Id,
                    line.Quantity,
                    txType,
                    invoiceNumber,
                    userId,
                    $"POS Sale: {invoiceNumber}",
                    sourceDocType: "Sale",
                    sourceDocId: sale.Id,
                    sourceDocNumber: invoiceNumber,
                    cancellationToken: cancellationToken);
            }

            var grandTotal = calc.GrandTotal;

            // Payments processing
            decimal paidTotal = 0m;
            if (request.Payments != null && request.Payments.Any())
            {
                foreach (var p in request.Payments)
                {
                    sale.Payments.Add(new SalePayment
                    {
                        TenantId = tenantId,
                        PaymentMethod = p.PaymentMethod,
                        Amount = p.Amount,
                        ReferenceNumber = p.ReferenceNumber,
                        Notes = p.Notes
                    });
                    paidTotal += p.Amount;
                }
            }
            else
            {
                // Default to primary payment method
                decimal payAmt = 0m;
                if (request.PrimaryPaymentMethod == PaymentMethodType.Credit)
                {
                    payAmt = request.PaidAmount;
                }
                else
                {
                    payAmt = request.PaidAmount > 0 ? request.PaidAmount : grandTotal;
                }
                sale.Payments.Add(new SalePayment
                {
                    TenantId = tenantId,
                    PaymentMethod = request.PrimaryPaymentMethod,
                    Amount = payAmt
                });
                paidTotal = payAmt;
            }

            sale.PaidAmount = paidTotal;
            if (paidTotal > grandTotal)
            {
                sale.ChangeGiven = paidTotal - grandTotal;
                sale.BalanceDue = 0m;
            }
            else
            {
                sale.ChangeGiven = 0m;
                sale.BalanceDue = grandTotal - paidTotal;
            }

            // Customer Accounts Receivable Validation & Ledger Entry
            if (request.PrimaryPaymentMethod == PaymentMethodType.Credit && customer == null)
            {
                throw new InvalidOperationException("A registered customer is required for credit sales. Walk-in customers cannot take credit.");
            }

            if (customer != null && (sale.BalanceDue > 0 || request.PrimaryPaymentMethod == PaymentMethodType.Credit))
            {
                if (customer.IsCreditBlocked)
                {
                    throw new InvalidOperationException($"Customer '{customer.Name}' is blocked from credit purchases.");
                }

                if (customer.CreditLimit > 0 && (customer.OutstandingBalance + sale.BalanceDue) > customer.CreditLimit)
                {
                    if (!request.IsCreditLimitOverride)
                    {
                        throw new InvalidOperationException(
                            $"Credit limit exceeded for customer '{customer.Name}'. Limit: ₹{customer.CreditLimit:N2}, Current Outstanding: ₹{customer.OutstandingBalance:N2}, New Due: ₹{sale.BalanceDue:N2}. Manager override required.");
                    }

                    sale.IsCreditLimitOverridden = true;
                    sale.CreditLimitOverrideUserId = request.CreditLimitOverrideUserId ?? userId;
                    sale.CreditLimitOverrideReason = string.IsNullOrWhiteSpace(request.CreditLimitOverrideReason)
                        ? "Manager approved credit limit override"
                        : request.CreditLimitOverrideReason.Trim();
                    sale.CreditLimitOverrideAt = DateTime.UtcNow;
                }

                // Calculate Due Date based on customer CreditDays
                var creditDays = customer.CreditDays > 0 ? customer.CreditDays : 30;
                sale.DueDate = request.DueDate ?? DateTime.UtcNow.AddDays(creditDays);

                if (sale.BalanceDue > 0)
                {
                    customer.OutstandingBalance += sale.BalanceDue;

                    sale.LedgerEntries.Add(new CustomerReceivableLedger
                    {
                        TenantId = tenantId,
                        CustomerId = customer.Id,
                        CompanyId = branch.CompanyId,
                        BranchId = branch.Id,
                        Sale = sale,
                        EntryType = ReceivableEntryType.InvoiceDebit,
                        EntryDate = sale.InvoiceDate,
                        ReferenceNumber = invoiceNumber,
                        DebitAmount = sale.BalanceDue,
                        CreditAmount = 0m,
                        RunningBalance = customer.OutstandingBalance,
                        Description = $"Credit Sale Invoice: {invoiceNumber} (Due: {sale.DueDate:yyyy-MM-dd})",
                        CreatedByUserId = userId
                    });
                }
            }

            await _context.Sales.AddAsync(sale, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return await GetSaleByIdAsync(sale.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<SaleDto> UpdateSaleAsync(
        Guid saleId,
        CheckoutSaleRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (request.Items == null || !request.Items.Any())
            throw new ArgumentException("Updated bill must contain at least one item.", nameof(request.Items));

        var tenantId = RequireTenantId();

        var sale = await _context.Sales
            .Include(s => s.Branch)
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .Include(s => s.Returns)
            .FirstOrDefaultAsync(s => s.Id == saleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Sale {saleId} not found.");

        if (sale.Status == SaleStatus.Cancelled || sale.Status == SaleStatus.Held)
            throw new InvalidOperationException("Cancelled or held bills cannot be edited via UpdateSale.");

        if (sale.Returns.Any())
            throw new InvalidOperationException("Invoices that already have sales returns processed cannot be edited directly.");

        if (_authService != null && userId != Guid.Empty)
        {
            await _authService.EnsureBranchAccessAsync(userId, sale.BranchId, cancellationToken);
        }

        if (_featureAccessService != null)
        {
            await _featureAccessService.EnsureEnabledAsync(tenantId, sale.BranchId, "bill.edit", cancellationToken);
        }

        var branch = sale.Branch
            ?? await _context.Branches.FirstOrDefaultAsync(b => b.Id == sale.BranchId, cancellationToken)
            ?? throw new KeyNotFoundException($"Branch {sale.BranchId} not found.");

        if (branch.CompanyId != Guid.Empty && branch.Company == null)
        {
            branch.Company = await _context.Companies
                .FirstOrDefaultAsync(c => c.Id == branch.CompanyId, cancellationToken);
        }

        Customer? newCustomer = null;
        if (request.CustomerId.HasValue && request.CustomerId.Value != Guid.Empty)
        {
            newCustomer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value, cancellationToken);
        }

        var taxSetting = await _context.TenantTaxSettings
            .FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);
        var taxInclusive = taxSetting?.IsTaxInclusivePricing ?? true;

        bool isInterState = BillingCalculationEngine.ResolveIsInterState(
            newCustomer?.State,
            newCustomer?.GSTIN ?? request.CustomerGstin,
            branch.State,
            branch.StateCode,
            branch.Company?.StateCode);

        var lineInputs = new List<BillingLineInput>(request.Items.Count);
        foreach (var itemReq in request.Items)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.Unit)
                .Include(v => v.TaxRate)
                .FirstOrDefaultAsync(v => v.Id == itemReq.ProductVariantId, cancellationToken)
                ?? throw new KeyNotFoundException($"Product variant {itemReq.ProductVariantId} not found.");

            lineInputs.Add(new BillingLineInput
            {
                Variant = variant,
                Quantity = itemReq.Quantity,
                UnitPrice = itemReq.UnitPrice,
                DiscountPercentage = itemReq.DiscountPercentage,
                DiscountAmount = itemReq.DiscountAmount
            });
        }

        var calc = BillingCalculationEngine.Calculate(
            lineInputs,
            request.DocumentType,
            taxInclusive,
            isInterState,
            request.BillDiscountPercentage,
            request.BillDiscountAmount);

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            // 1. Reverse previous stock deductions cleanly in ledger
            foreach (var oldItem in sale.Items.ToList())
            {
                await _inventoryService.StockInAsync(
                    sale.BranchId,
                    oldItem.ProductVariantId,
                    oldItem.Quantity,
                    StockTransactionType.StockAdjustmentPlus,
                    sale.InvoiceNumber,
                    userId,
                    $"Bill Edit Reversal: {sale.InvoiceNumber}",
                    sourceDocType: "SaleEditReversal",
                    sourceDocId: sale.Id,
                    sourceDocNumber: sale.InvoiceNumber,
                    cancellationToken: cancellationToken);
            }

            // 2. Reverse prior AR balance if old bill had unpaid balance
            if (sale.BalanceDue > 0 && sale.CustomerId.HasValue)
            {
                var oldCustomer = await _context.Customers
                    .FirstOrDefaultAsync(c => c.Id == sale.CustomerId.Value, cancellationToken);
                if (oldCustomer != null)
                {
                    oldCustomer.OutstandingBalance = Math.Max(0m, oldCustomer.OutstandingBalance - sale.BalanceDue);
                    await _context.CustomerReceivableLedgers.AddAsync(new CustomerReceivableLedger
                    {
                        TenantId = tenantId,
                        CustomerId = oldCustomer.Id,
                        CompanyId = sale.CompanyId,
                        BranchId = sale.BranchId,
                        SaleId = sale.Id,
                        EntryType = ReceivableEntryType.AdjustmentCredit,
                        EntryDate = sale.InvoiceDate,
                        ReferenceNumber = sale.InvoiceNumber,
                        DebitAmount = 0m,
                        CreditAmount = sale.BalanceDue,
                        RunningBalance = oldCustomer.OutstandingBalance,
                        Description = $"Bill Edit AR Reversal: {sale.InvoiceNumber}",
                        CreatedByUserId = userId
                    }, cancellationToken);
                }
            }

            var oldGrandTotal = sale.GrandTotal;
            var oldItemCount = sale.Items.Count;

            // 3. Update bill header & customer addresses (preserve InvoiceNumber and InvoiceDate)
            sale.DocumentType = request.DocumentType;
            sale.CustomerId = newCustomer?.Id;
            sale.CustomerName = newCustomer?.Name ?? (string.IsNullOrWhiteSpace(request.CustomerName) ? "Walk-in Customer" : request.CustomerName.Trim());
            sale.CustomerLegalName = newCustomer?.LegalName ?? request.CustomerLegalName?.Trim();
            sale.CustomerTradeName = newCustomer?.TradeName ?? request.CustomerTradeName?.Trim();
            sale.CustomerPhone = newCustomer?.Phone ?? request.CustomerPhone?.Trim();
            sale.CustomerGstin = newCustomer?.GSTIN ?? request.CustomerGstin?.Trim()?.ToUpper();

            var resolvedBillingAddr = !string.IsNullOrWhiteSpace(request.CustomerBillingAddress)
                ? request.CustomerBillingAddress.Trim()
                : (newCustomer?.Address ?? newCustomer?.RegisteredAddress ?? request.CustomerAddress?.Trim());
            sale.CustomerAddress = resolvedBillingAddr;
            sale.CustomerBillingAddress = resolvedBillingAddr;
            sale.CustomerDeliveryAddress = !string.IsNullOrWhiteSpace(request.CustomerDeliveryAddress)
                ? request.CustomerDeliveryAddress.Trim()
                : (!string.IsNullOrWhiteSpace(newCustomer?.DeliveryAddress) ? newCustomer.DeliveryAddress : resolvedBillingAddr);
            sale.CustomerVerificationStatusSnapshot = !string.IsNullOrWhiteSpace(request.CustomerVerificationStatusSnapshot)
                ? request.CustomerVerificationStatusSnapshot
                : (newCustomer != null ? GstinVerificationService.FormatVerificationStatusLabel(newCustomer.VerificationStatus) : null);

            sale.PrimaryPaymentMethod = request.PrimaryPaymentMethod;
            sale.Notes = request.Notes;
            sale.EWayBillNumber = string.IsNullOrWhiteSpace(request.EWayBillNumber) ? null : request.EWayBillNumber.Trim();
            sale.VehicleDetails = string.IsNullOrWhiteSpace(request.VehicleDetails) ? null : request.VehicleDetails.Trim();
            sale.SubTotal = calc.SubTotal;
            sale.ItemDiscountTotal = calc.ItemDiscountTotal;
            sale.BillDiscountPercentage = calc.BillDiscountPercentage;
            sale.BillDiscountAmount = calc.BillDiscountAmount;
            sale.TotalDiscountAmount = calc.TotalDiscountAmount;
            sale.TaxableAmount = calc.TaxableAmount;
            sale.CgstAmount = calc.CgstAmount;
            sale.SgstAmount = calc.SgstAmount;
            sale.IgstAmount = calc.IgstAmount;
            sale.TotalTaxAmount = calc.TotalTaxAmount;
            sale.RoundOffAmount = calc.RoundOffAmount;
            sale.GrandTotal = calc.GrandTotal;

            // 4. Replace items and apply fresh stock deductions
            _context.SaleItems.RemoveRange(sale.Items.ToList());
            sale.Items.Clear();

            var txType = request.DocumentType == DocumentType.GstTaxInvoice
                ? StockTransactionType.SaleGst
                : StockTransactionType.SaleNonGst;

            foreach (var line in calc.Lines)
            {
                var updatedItem = new SaleItem
                {
                    TenantId = tenantId,
                    SaleId = sale.Id,
                    ProductVariantId = line.Variant.Id,
                    ProductName = line.Variant.Product?.Name ?? string.Empty,
                    VariantName = line.Variant.VariantName,
                    SKU = line.Variant.SKU,
                    Barcode = line.Variant.PrimaryBarcode,
                    HsnCode = line.Variant.Product?.HsnCode,
                    UnitName = line.Variant.Unit?.Name ?? "Units",
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    UnitCost = line.Variant.PurchasePrice,
                    DiscountPercentage = line.DiscountPercentage,
                    DiscountAmount = line.ItemDiscount,
                    TaxRateId = line.Variant.TaxRateId,
                    TaxRatePercentage = line.RatePercentage,
                    CgstPercentage = line.CgstRate,
                    SgstPercentage = line.SgstRate,
                    IgstPercentage = line.IgstRate,
                    TaxableAmount = line.TaxableAmount,
                    CgstAmount = line.CgstAmount,
                    SgstAmount = line.SgstAmount,
                    IgstAmount = line.IgstAmount,
                    TotalTaxAmount = line.TotalTaxAmount,
                    LineTotal = line.LineTotal
                };
                sale.Items.Add(updatedItem);
                _context.Entry(updatedItem).State = EntityState.Added;

                await _inventoryService.StockOutAsync(
                    sale.BranchId,
                    line.Variant.Id,
                    line.Quantity,
                    txType,
                    sale.InvoiceNumber,
                    userId,
                    $"POS Bill Edit: {sale.InvoiceNumber}",
                    sourceDocType: "SaleEdit",
                    sourceDocId: sale.Id,
                    sourceDocNumber: sale.InvoiceNumber,
                    cancellationToken: cancellationToken);
            }

            // 5. Replace payments & recompute paid/change/balanceDue
            _context.SalePayments.RemoveRange(sale.Payments.ToList());
            sale.Payments.Clear();

            decimal paidTotal = 0m;
            if (request.Payments != null && request.Payments.Any())
            {
                foreach (var p in request.Payments)
                {
                    var sp = new SalePayment
                    {
                        TenantId = tenantId,
                        SaleId = sale.Id,
                        PaymentMethod = p.PaymentMethod,
                        Amount = p.Amount,
                        ReferenceNumber = p.ReferenceNumber,
                        Notes = p.Notes
                    };
                    sale.Payments.Add(sp);
                    _context.Entry(sp).State = EntityState.Added;
                    paidTotal += p.Amount;
                }
            }
            else
            {
                decimal payAmt = request.PrimaryPaymentMethod == PaymentMethodType.Credit
                    ? request.PaidAmount
                    : (request.PaidAmount > 0 ? request.PaidAmount : calc.GrandTotal);
                var sp = new SalePayment
                {
                    TenantId = tenantId,
                    SaleId = sale.Id,
                    PaymentMethod = request.PrimaryPaymentMethod,
                    Amount = payAmt
                };
                sale.Payments.Add(sp);
                _context.Entry(sp).State = EntityState.Added;
                paidTotal = payAmt;
            }

            sale.PaidAmount = paidTotal;
            if (paidTotal >= calc.GrandTotal)
            {
                sale.ChangeGiven = paidTotal - calc.GrandTotal;
                sale.BalanceDue = 0m;
            }
            else
            {
                sale.ChangeGiven = 0m;
                sale.BalanceDue = calc.GrandTotal - paidTotal;
            }

            if (request.PrimaryPaymentMethod == PaymentMethodType.Credit && newCustomer == null)
                throw new InvalidOperationException("A registered customer is required for credit sales.");

            if (newCustomer != null && (sale.BalanceDue > 0 || request.PrimaryPaymentMethod == PaymentMethodType.Credit))
            {
                if (newCustomer.IsCreditBlocked)
                    throw new InvalidOperationException($"Customer '{newCustomer.Name}' is blocked from credit purchases.");

                var creditDays = newCustomer.CreditDays > 0 ? newCustomer.CreditDays : 30;
                sale.DueDate = request.DueDate ?? DateTime.UtcNow.AddDays(creditDays);

                if (sale.BalanceDue > 0)
                {
                    newCustomer.OutstandingBalance += sale.BalanceDue;
                    await _context.CustomerReceivableLedgers.AddAsync(new CustomerReceivableLedger
                    {
                        TenantId = tenantId,
                        CustomerId = newCustomer.Id,
                        CompanyId = sale.CompanyId,
                        BranchId = sale.BranchId,
                        SaleId = sale.Id,
                        EntryType = ReceivableEntryType.InvoiceDebit,
                        EntryDate = sale.InvoiceDate,
                        ReferenceNumber = sale.InvoiceNumber,
                        DebitAmount = sale.BalanceDue,
                        CreditAmount = 0m,
                        RunningBalance = newCustomer.OutstandingBalance,
                        Description = $"Bill Edit Revised Debit: {sale.InvoiceNumber}",
                        CreatedByUserId = userId
                    }, cancellationToken);
                }
            }

            await _context.AuditLogs.AddAsync(new AuditLog
            {
                TenantId = tenantId,
                UserId = userId,
                Action = "UPDATE_SALE",
                EntityName = "Sale",
                EntityId = sale.Id.ToString(),
                OldValuesJson = JsonSerializer.Serialize(new { OldTotal = oldGrandTotal, OldItems = oldItemCount }),
                NewValuesJson = JsonSerializer.Serialize(new { sale.InvoiceNumber, NewTotal = sale.GrandTotal, NewItems = sale.Items.Count, sale.CustomerName })
            }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetSaleByIdAsync(sale.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    // ==========================================
    // HOLD & RESUME BILLS
    // ==========================================

    public async Task<SaleDto> HoldSaleAsync(
        CheckoutSaleRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var heldNumber = $"HELD-{Guid.NewGuid():N}"[..12].ToUpper();
        var branch = await _context.Branches.FirstOrDefaultAsync(b => b.Id == request.BranchId, cancellationToken);

        var resolvedHoldBilling = !string.IsNullOrWhiteSpace(request.CustomerBillingAddress)
            ? request.CustomerBillingAddress.Trim()
            : request.CustomerAddress?.Trim();
        var resolvedHoldDelivery = !string.IsNullOrWhiteSpace(request.CustomerDeliveryAddress)
            ? request.CustomerDeliveryAddress.Trim()
            : resolvedHoldBilling;

        var sale = new Sale
        {
            TenantId = tenantId,
            CompanyId = branch?.CompanyId,
            BranchId = request.BranchId,
            CounterId = request.CounterId,
            UserId = userId,
            CustomerId = request.CustomerId,
            InvoiceNumber = heldNumber,
            DocumentType = request.DocumentType,
            InvoiceDate = DateTime.UtcNow,
            Status = SaleStatus.Held,
            CustomerName = string.IsNullOrWhiteSpace(request.CustomerName) ? "Walk-in Customer" : request.CustomerName.Trim(),
            CustomerPhone = request.CustomerPhone,
            CustomerBillingAddress = resolvedHoldBilling,
            CustomerDeliveryAddress = resolvedHoldDelivery,
            Notes = request.Notes,
            EWayBillNumber = string.IsNullOrWhiteSpace(request.EWayBillNumber) ? null : request.EWayBillNumber.Trim(),
            VehicleDetails = string.IsNullOrWhiteSpace(request.VehicleDetails) ? null : request.VehicleDetails.Trim()
        };

        decimal subtotal = 0m;
        foreach (var itemReq in request.Items)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.Unit)
                .FirstOrDefaultAsync(v => v.Id == itemReq.ProductVariantId, cancellationToken);

            if (variant == null) continue;

            var unitPrice = itemReq.UnitPrice > 0 ? itemReq.UnitPrice : variant.SellingPrice;
            var lineTotal = itemReq.Quantity * unitPrice;
            subtotal += lineTotal;

            sale.Items.Add(new SaleItem
            {
                TenantId = tenantId,
                ProductVariantId = variant.Id,
                ProductName = variant.Product?.Name ?? string.Empty,
                VariantName = variant.VariantName,
                SKU = variant.SKU,
                Barcode = variant.PrimaryBarcode,
                UnitName = variant.Unit?.Name ?? "Units",
                Quantity = itemReq.Quantity,
                UnitPrice = unitPrice,
                LineTotal = lineTotal
            });
        }

        sale.SubTotal = subtotal;
        sale.GrandTotal = subtotal;

        await _context.Sales.AddAsync(sale, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetSaleByIdAsync(sale.Id, cancellationToken);
    }

    public async Task<List<SaleDto>> GetHeldSalesAsync(Guid branchId, CancellationToken cancellationToken = default)
    {
        var list = await _context.Sales
            .Include(s => s.Branch)
            .Include(s => s.User)
            .Include(s => s.Items)
            .Where(s => s.BranchId == branchId && s.Status == SaleStatus.Held)
            .OrderByDescending(s => s.InvoiceDate)
            .ToListAsync(cancellationToken);

        await PopulateCompaniesAsync(list, cancellationToken);
        return list.Select(MapSaleDto).ToList();
    }

    public async Task<bool> DeleteHeldSaleAsync(Guid saleId, CancellationToken cancellationToken = default)
    {
        var sale = await _context.Sales
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == saleId && s.Status == SaleStatus.Held, cancellationToken);

        if (sale == null) return false;

        _context.SaleItems.RemoveRange(sale.Items);
        _context.Sales.Remove(sale);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ==========================================
    // INVOICE LOOKUPS & HISTORY
    // ==========================================

    public async Task<SaleDto> GetSaleByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var sale = await _context.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Counter)
            .Include(s => s.User)
            .Include(s => s.Customer)
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .Include(s => s.Returns)
                .ThenInclude(r => r.Items)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Sale {id} not found.");

        if (sale.Branch != null && sale.Branch.CompanyId != Guid.Empty && sale.Branch.Company == null)
        {
            sale.Branch.Company = await _context.Companies
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == sale.Branch.CompanyId, cancellationToken);
        }

        return MapSaleDto(sale);
    }

    public async Task<SaleDto> GetSaleByInvoiceNumberAsync(string invoiceNumber, CancellationToken cancellationToken = default)
    {
        var normalized = invoiceNumber.Trim().ToLower();
        var sale = await _context.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Counter)
            .Include(s => s.User)
            .Include(s => s.Customer)
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .Include(s => s.Returns)
                .ThenInclude(r => r.Items)
            .FirstOrDefaultAsync(s => s.InvoiceNumber.ToLower() == normalized, cancellationToken)
            ?? throw new KeyNotFoundException($"Invoice '{invoiceNumber}' not found.");

        if (sale.Branch != null && sale.Branch.CompanyId != Guid.Empty && sale.Branch.Company == null)
        {
            sale.Branch.Company = await _context.Companies
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == sale.Branch.CompanyId, cancellationToken);
        }

        return MapSaleDto(sale);
    }

    public async Task<List<SaleDto>> GetSalesHistoryAsync(
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        DocumentType? docType,
        SaleStatus? status,
        string? search,
        Guid? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Counter)
            .Include(s => s.User)
            .Include(s => s.Customer)
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .Include(s => s.Returns)
                .ThenInclude(r => r.Items)
            .Where(s => s.Status != SaleStatus.Held);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(s => s.CompanyId == companyId.Value || (s.Branch != null && s.Branch.CompanyId == companyId.Value));

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(s => s.BranchId == branchId.Value);

        if (fromDate.HasValue)
            query = query.Where(s => s.InvoiceDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(s => s.InvoiceDate <= toDate.Value);

        if (docType.HasValue)
            query = query.Where(s => s.DocumentType == docType.Value);

        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(x =>
                x.InvoiceNumber.ToLower().Contains(s) ||
                x.CustomerName.ToLower().Contains(s) ||
                (x.CustomerLegalName != null && x.CustomerLegalName.ToLower().Contains(s)) ||
                (x.CustomerTradeName != null && x.CustomerTradeName.ToLower().Contains(s)) ||
                (x.CustomerPhone != null && x.CustomerPhone.Contains(s)));
        }

        var list = await query
            .OrderByDescending(s => s.InvoiceDate)
            .Take(150)
            .ToListAsync(cancellationToken);

        await PopulateCompaniesAsync(list, cancellationToken);
        return list.Select(MapSaleDto).ToList();
    }

    private async Task PopulateCompaniesAsync(List<Sale> sales, CancellationToken cancellationToken)
    {
        var companyIds = sales
            .Select(s => s.CompanyId ?? (s.Branch != null ? s.Branch.CompanyId : Guid.Empty))
            .Where(cid => cid != Guid.Empty)
            .Distinct()
            .ToList();

        if (companyIds.Any())
        {
            var companies = await _context.Companies
                .Where(c => companyIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, cancellationToken);

            foreach (var s in sales)
            {
                var cid = s.CompanyId ?? s.Branch?.CompanyId ?? Guid.Empty;
                if (cid != Guid.Empty && companies.TryGetValue(cid, out var comp))
                {
                    s.Company = comp;
                    if (s.Branch != null && s.Branch.Company == null)
                    {
                        s.Branch.Company = comp;
                    }
                }
            }
        }
    }

    // ==========================================
    // CANCEL & RETURN INVOICES
    // ==========================================

    public async Task<SaleDto> CancelSaleAsync(
        Guid saleId,
        string reason,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var sale = await _context.Sales
            .Include(s => s.Items)
            .Include(s => s.Customer)
            .FirstOrDefaultAsync(s => s.Id == saleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Sale {saleId} not found.");

        if (sale.Status == SaleStatus.Cancelled)
            throw new InvalidOperationException("Sale is already cancelled.");

        // Restore inventory balances
        foreach (var item in sale.Items)
        {
            await _inventoryService.StockInAsync(
                sale.BranchId,
                item.ProductVariantId,
                item.Quantity,
                StockTransactionType.CustomerReturn,
                sale.InvoiceNumber,
                userId,
                $"Invoice Cancellation: {reason}",
                sourceDocType: "SaleCancellation",
                sourceDocId: sale.Id,
                sourceDocNumber: sale.InvoiceNumber,
                cancellationToken: cancellationToken);
        }

        // Revert unpaid customer balance if any and record ledger entry
        if (sale.BalanceDue > 0 && sale.Customer != null)
        {
            sale.Customer.OutstandingBalance -= sale.BalanceDue;

            await _context.CustomerReceivableLedgers.AddAsync(new CustomerReceivableLedger
            {
                TenantId = sale.TenantId,
                CustomerId = sale.Customer.Id,
                CompanyId = sale.CompanyId,
                BranchId = sale.BranchId,
                SaleId = sale.Id,
                EntryType = ReceivableEntryType.AdjustmentCredit,
                EntryDate = DateTime.UtcNow,
                ReferenceNumber = sale.InvoiceNumber,
                DebitAmount = 0m,
                CreditAmount = sale.BalanceDue,
                RunningBalance = sale.Customer.OutstandingBalance,
                Description = $"Invoice Cancellation adjustment: {sale.InvoiceNumber} ({reason})",
                CreatedByUserId = userId
            }, cancellationToken);
        }

        sale.Status = SaleStatus.Cancelled;
        sale.CancelledAt = DateTime.UtcNow;
        sale.CancelledByUserId = userId;
        sale.CancellationReason = reason;

        await _context.SaveChangesAsync(cancellationToken);
        return await GetSaleByIdAsync(saleId, cancellationToken);
    }

    public async Task<SaleDto> CreateSalesReturnAsync(
        CreateSalesReturnRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var result = await ProcessReturnOrExchangeAsync(request, userId, cancellationToken);
        return await GetSaleByIdAsync(result.OriginalSaleId, cancellationToken);
    }

    public async Task<SalesReturnDto> ProcessReturnOrExchangeAsync(
        CreateSalesReturnRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (request.Items == null || !request.Items.Any())
            throw new ArgumentException("At least one item must be selected for return.", nameof(request.Items));

        var tenantId = RequireTenantId();

        var originalSale = await _context.Sales
            .Include(s => s.Items)
            .Include(s => s.Branch)
            .Include(s => s.Customer)
            .Include(s => s.Returns)
                .ThenInclude(r => r.Items)
            .FirstOrDefaultAsync(s => s.Id == request.OriginalSaleId, cancellationToken)
            ?? throw new KeyNotFoundException($"Original sale {request.OriginalSaleId} not found.");

        if (originalSale.Status == SaleStatus.Cancelled || originalSale.Status == SaleStatus.Held)
            throw new InvalidOperationException("Cancelled or held bills cannot be returned.");

        var targetBranchId = request.BranchId != Guid.Empty ? request.BranchId : originalSale.BranchId;
        if (targetBranchId != originalSale.BranchId)
            throw new InvalidOperationException("Returns and exchanges must be processed at the original billing branch.");

        if (_authService != null && userId != Guid.Empty)
        {
            var authorizedBranches = await _authService.GetAuthorizedBranchIdsAsync(userId, cancellationToken);
            if (!authorizedBranches.Contains(targetBranchId))
                throw new UnauthorizedAccessException("Access denied: you are not authorized for this branch.");
        }

        var branch = originalSale.Branch
            ?? await _context.Branches.FirstOrDefaultAsync(b => b.Id == targetBranchId, cancellationToken);
        if (branch != null && branch.CompanyId != Guid.Empty && branch.Company == null)
        {
            branch.Company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == branch.CompanyId, cancellationToken);
        }

        // Compute remaining returnable quantity per SaleItem
        var returnedBySaleItemId = new Dictionary<Guid, decimal>();
        var unlinkedReturnedByVariantId = new Dictionary<Guid, decimal>();
        foreach (var prevRet in originalSale.Returns)
        {
            foreach (var prevItem in prevRet.Items)
            {
                if (prevItem.SaleItemId.HasValue)
                {
                    returnedBySaleItemId[prevItem.SaleItemId.Value] =
                        returnedBySaleItemId.GetValueOrDefault(prevItem.SaleItemId.Value) + prevItem.Quantity;
                }
                else
                {
                    unlinkedReturnedByVariantId[prevItem.ProductVariantId] =
                        unlinkedReturnedByVariantId.GetValueOrDefault(prevItem.ProductVariantId) + prevItem.Quantity;
                }
            }
        }

        decimal sumLineTotals = originalSale.Items.Sum(i => i.LineTotal);
        decimal billDiscountRatio = (originalSale.BillDiscountAmount > 0 && sumLineTotals > 0)
            ? originalSale.BillDiscountAmount / sumLineTotals
            : 0m;

        // Track requested quantities per SaleItem to prevent exceeding purchased quantity within one request
        var requestedBySaleItemId = new Dictionary<Guid, decimal>();
        var preparedReturnLines = new List<(SaleItem? OriginalItem, SalesReturnItemRequest Req, ProductVariant? Variant, decimal UnitPrice, decimal LineRefund, decimal Taxable, decimal Cgst, decimal Sgst, decimal Igst, decimal Tax)>();

        foreach (var itemReq in request.Items)
        {
            if (itemReq.Quantity <= 0)
                throw new ArgumentException("Return quantity must be greater than zero.", nameof(request.Items));

            SaleItem? matchedSaleItem = null;
            if (itemReq.SaleItemId.HasValue && itemReq.SaleItemId.Value != Guid.Empty)
            {
                matchedSaleItem = originalSale.Items.FirstOrDefault(i => i.Id == itemReq.SaleItemId.Value)
                    ?? throw new InvalidOperationException($"Original invoice item {itemReq.SaleItemId} was not found on invoice {originalSale.InvoiceNumber}.");
            }
            else
            {
                matchedSaleItem = originalSale.Items.FirstOrDefault(i => i.ProductVariantId == itemReq.ProductVariantId);
            }

            if (matchedSaleItem != null)
            {
                var priorReturned = returnedBySaleItemId.GetValueOrDefault(matchedSaleItem.Id)
                    + unlinkedReturnedByVariantId.GetValueOrDefault(matchedSaleItem.ProductVariantId)
                    + requestedBySaleItemId.GetValueOrDefault(matchedSaleItem.Id);
                var remainingQty = matchedSaleItem.Quantity - priorReturned;

                if (itemReq.Quantity > remainingQty + 0.001m)
                {
                    throw new InvalidOperationException(
                        $"Cannot return {itemReq.Quantity:N2} of '{matchedSaleItem.ProductName}'. Only {Math.Max(0m, remainingQty):N2} remaining returnable.");
                }

                requestedBySaleItemId[matchedSaleItem.Id] = requestedBySaleItemId.GetValueOrDefault(matchedSaleItem.Id) + itemReq.Quantity;
            }

            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.Unit)
                .FirstOrDefaultAsync(v => v.Id == itemReq.ProductVariantId, cancellationToken);

            decimal netLineTotal = matchedSaleItem != null
                ? Math.Round(matchedSaleItem.LineTotal * (1m - billDiscountRatio), 2)
                : 0m;
            decimal defaultUnitRefund = matchedSaleItem != null && matchedSaleItem.Quantity > 0
                ? Math.Round(netLineTotal / matchedSaleItem.Quantity, 2)
                : (variant?.SellingPrice ?? 0m);

            decimal unitPrice = itemReq.UnitPrice > 0 ? itemReq.UnitPrice : defaultUnitRefund;
            decimal lineRefund = Math.Round(itemReq.Quantity * unitPrice, 2);

            decimal lineTaxable = lineRefund;
            decimal lineCgst = 0m, lineSgst = 0m, lineIgst = 0m, lineTax = 0m;
            if (matchedSaleItem != null && matchedSaleItem.Quantity > 0 && originalSale.DocumentType == DocumentType.GstTaxInvoice)
            {
                var taxFactor = (netLineTotal > 0 ? lineRefund / netLineTotal : itemReq.Quantity / matchedSaleItem.Quantity);
                lineTax = Math.Round(matchedSaleItem.TotalTaxAmount * (1m - billDiscountRatio) * taxFactor, 2);
                lineCgst = Math.Round(matchedSaleItem.CgstAmount * (1m - billDiscountRatio) * taxFactor, 2);
                lineSgst = Math.Round(matchedSaleItem.SgstAmount * (1m - billDiscountRatio) * taxFactor, 2);
                lineIgst = Math.Round(matchedSaleItem.IgstAmount * (1m - billDiscountRatio) * taxFactor, 2);
                lineTaxable = Math.Max(0m, lineRefund - lineTax);
            }

            preparedReturnLines.Add((matchedSaleItem, itemReq, variant, unitPrice, lineRefund, lineTaxable, lineCgst, lineSgst, lineIgst, lineTax));
        }

        if (request.SettlementType == SalesReturnSettlementType.Exchange &&
            (request.ExchangeItems == null || !request.ExchangeItems.Any()))
        {
            throw new ArgumentException("At least one replacement item is required when Exchange mode is selected.", nameof(request.ExchangeItems));
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            string returnNumber;
            if (branch != null)
            {
                returnNumber = await GenerateNextInvoiceNumberAsync(tenantId, branch, DocumentType.SalesReturnNote, cancellationToken);
            }
            else
            {
                var count = await _context.SalesReturns.CountAsync(cancellationToken);
                returnNumber = $"SR-{DateTime.UtcNow:yyyyMMdd}-{(count + 1):D4}";
            }

            var salesReturn = new SalesReturn
            {
                TenantId = originalSale.TenantId,
                CompanyId = originalSale.CompanyId ?? branch?.CompanyId,
                BranchId = targetBranchId,
                CounterId = originalSale.CounterId,
                UserId = userId != Guid.Empty ? userId : null,
                OriginalSaleId = originalSale.Id,
                OriginalInvoiceNumber = originalSale.InvoiceNumber,
                CustomerId = originalSale.CustomerId,
                CustomerName = originalSale.CustomerName,
                CustomerPhone = originalSale.CustomerPhone,
                ReturnNumber = returnNumber,
                ReturnDate = DateTime.UtcNow,
                SettlementType = request.SettlementType,
                Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Customer Return / Exchange" : request.Reason.Trim(),
                RefundPaymentMethod = request.RefundPaymentMethod,
                PaymentReference = request.PaymentReference?.Trim(),
                PaymentDetails = request.PaymentDetails?.Trim()
            };

            decimal totalRefund = 0m;
            decimal totalRetTaxable = 0m, totalRetCgst = 0m, totalRetSgst = 0m, totalRetIgst = 0m, totalRetTax = 0m;

            foreach (var line in preparedReturnLines)
            {
                totalRefund += line.LineRefund;
                totalRetTaxable += line.Taxable;
                totalRetCgst += line.Cgst;
                totalRetSgst += line.Sgst;
                totalRetIgst += line.Igst;
                totalRetTax += line.Tax;

                salesReturn.Items.Add(new SalesReturnItem
                {
                    TenantId = originalSale.TenantId,
                    SaleItemId = line.OriginalItem?.Id ?? line.Req.SaleItemId,
                    ProductVariantId = line.Req.ProductVariantId,
                    ProductName = line.OriginalItem?.ProductName ?? line.Variant?.Product?.Name ?? line.Variant?.VariantName ?? "Item",
                    VariantName = line.OriginalItem?.VariantName ?? line.Variant?.VariantName ?? string.Empty,
                    SKU = line.OriginalItem?.SKU ?? line.Variant?.SKU ?? string.Empty,
                    HsnCode = line.OriginalItem?.HsnCode ?? line.Variant?.Product?.HsnCode,
                    UnitName = line.OriginalItem?.UnitName ?? line.Variant?.Unit?.Name ?? "Pcs",
                    Quantity = line.Req.Quantity,
                    UnitPrice = line.UnitPrice,
                    TaxRatePercentage = line.OriginalItem?.TaxRatePercentage ?? 0m,
                    TaxableAmount = line.Taxable,
                    CgstAmount = line.Cgst,
                    SgstAmount = line.Sgst,
                    IgstAmount = line.Igst,
                    TotalTaxAmount = line.Tax,
                    RefundAmount = line.LineRefund
                });

                // Re-credit returned stock into branch inventory
                await _inventoryService.StockInAsync(
                    targetBranchId,
                    line.Req.ProductVariantId,
                    line.Req.Quantity,
                    StockTransactionType.CustomerReturn,
                    returnNumber,
                    userId,
                    $"Sales {(request.SettlementType == SalesReturnSettlementType.Exchange ? "Exchange" : "Return")}: {salesReturn.Reason}",
                    sourceDocType: "SaleReturn",
                    sourceDocId: salesReturn.Id,
                    sourceDocNumber: returnNumber,
                    cancellationToken: cancellationToken);
            }

            salesReturn.RefundAmount = totalRefund;
            salesReturn.ReturnItemsTaxable = totalRetTaxable;
            salesReturn.ReturnItemsCgst = totalRetCgst;
            salesReturn.ReturnItemsSgst = totalRetSgst;
            salesReturn.ReturnItemsIgst = totalRetIgst;
            salesReturn.ReturnItemsTotalTax = totalRetTax;

            // Determine whether original bill is now fully or partially returned
            decimal totalOrigQty = originalSale.Items.Sum(i => i.Quantity);
            decimal totalReturnedQtyNow = originalSale.Returns.SelectMany(r => r.Items).Sum(i => i.Quantity)
                + salesReturn.Items.Sum(i => i.Quantity);
            originalSale.Status = totalOrigQty > 0 && totalReturnedQtyNow >= totalOrigQty - 0.001m
                ? SaleStatus.Refunded
                : SaleStatus.PartiallyRefunded;

            Sale? exchangeSale = null;

            if (request.SettlementType == SalesReturnSettlementType.Exchange)
            {
                if (branch == null)
                    throw new KeyNotFoundException($"Branch {targetBranchId} not found for exchange billing.");

                if (branch.CompanyId != Guid.Empty && branch.Company == null)
                {
                    branch.Company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == branch.CompanyId, cancellationToken);
                }

                var taxSetting = await _context.TenantTaxSettings.FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);
                var taxInclusive = taxSetting?.IsTaxInclusivePricing ?? true;
                var exchangeDocType = request.ExchangeDocumentType ?? originalSale.DocumentType;

                bool isInterState = BillingCalculationEngine.ResolveIsInterState(
                    originalSale.Customer?.State,
                    originalSale.CustomerGstin ?? originalSale.Customer?.GSTIN,
                    branch.State,
                    branch.StateCode,
                    branch.Company?.StateCode);

                var exchangeInputs = new List<BillingLineInput>(request.ExchangeItems!.Count);
                foreach (var exItemReq in request.ExchangeItems)
                {
                    var exVariant = await _context.ProductVariants
                        .Include(v => v.Product)
                        .Include(v => v.Unit)
                        .Include(v => v.TaxRate)
                        .FirstOrDefaultAsync(v => v.Id == exItemReq.ProductVariantId, cancellationToken)
                        ?? throw new KeyNotFoundException($"Exchange product variant {exItemReq.ProductVariantId} not found.");

                    exchangeInputs.Add(new BillingLineInput
                    {
                        Variant = exVariant,
                        Quantity = exItemReq.Quantity,
                        UnitPrice = exItemReq.UnitPrice,
                        DiscountPercentage = exItemReq.DiscountPercentage,
                        DiscountAmount = exItemReq.DiscountAmount
                    });
                }

                var exCalc = BillingCalculationEngine.Calculate(
                    exchangeInputs,
                    exchangeDocType,
                    taxInclusive,
                    isInterState,
                    request.ExchangeBillDiscountPercentage,
                    request.ExchangeBillDiscountAmount);

                var exchangeInvNumber = await GenerateNextInvoiceNumberAsync(tenantId, branch, exchangeDocType, cancellationToken);
                var exchangeTotal = exCalc.GrandTotal;

                exchangeSale = new Sale
                {
                    TenantId = tenantId,
                    CompanyId = branch.CompanyId,
                    BranchId = targetBranchId,
                    CounterId = originalSale.CounterId,
                    UserId = userId != Guid.Empty ? userId : null,
                    CustomerId = originalSale.CustomerId,
                    InvoiceNumber = exchangeInvNumber,
                    DocumentType = exchangeDocType,
                    InvoiceDate = DateTime.UtcNow,
                    Status = SaleStatus.Completed,
                    SellerLegalName = branch.Company?.LegalName,
                    SellerTradeName = branch.Company?.TradeName,
                    SellerGstin = branch.Company?.GSTIN,
                    SellerAddress = !string.IsNullOrWhiteSpace(branch.AddressLine1)
                        ? string.Join(", ", new[] { branch.AddressLine1, branch.AddressLine2, branch.City, branch.Pincode }.Where(x => !string.IsNullOrWhiteSpace(x)))
                        : branch.Company?.AddressLine1,
                    SellerCity = branch.City ?? branch.Company?.City,
                    SellerState = branch.State ?? branch.Company?.State ?? "Tamil Nadu",
                    SellerStateCode = branch.StateCode ?? branch.Company?.StateCode ?? "33",
                    SellerPhone = branch.Phone ?? branch.Company?.Phone,
                    SellerEmail = branch.Email ?? branch.Company?.Email,
                    CustomerName = originalSale.CustomerName,
                    CustomerLegalName = originalSale.CustomerLegalName,
                    CustomerTradeName = originalSale.CustomerTradeName,
                    CustomerPhone = originalSale.CustomerPhone,
                    CustomerGstin = originalSale.CustomerGstin,
                    CustomerAddress = originalSale.CustomerAddress,
                    CustomerBillingAddress = originalSale.CustomerBillingAddress,
                    CustomerDeliveryAddress = originalSale.CustomerDeliveryAddress,
                    CustomerVerificationStatusSnapshot = originalSale.CustomerVerificationStatusSnapshot,
                    PrimaryPaymentMethod = exchangeTotal > totalRefund ? request.RefundPaymentMethod : PaymentMethodType.Other,
                    Notes = string.IsNullOrWhiteSpace(request.ExchangeNotes)
                        ? $"Exchange replacement against {returnNumber} (Original {originalSale.InvoiceNumber})"
                        : request.ExchangeNotes.Trim(),
                    SubTotal = exCalc.SubTotal,
                    ItemDiscountTotal = exCalc.ItemDiscountTotal,
                    BillDiscountPercentage = exCalc.BillDiscountPercentage,
                    BillDiscountAmount = exCalc.BillDiscountAmount,
                    TotalDiscountAmount = exCalc.TotalDiscountAmount,
                    TaxableAmount = exCalc.TaxableAmount,
                    CgstAmount = exCalc.CgstAmount,
                    SgstAmount = exCalc.SgstAmount,
                    IgstAmount = exCalc.IgstAmount,
                    TotalTaxAmount = exCalc.TotalTaxAmount,
                    RoundOffAmount = exCalc.RoundOffAmount,
                    GrandTotal = exchangeTotal
                };

                var stockOutType = exchangeDocType == DocumentType.GstTaxInvoice
                    ? StockTransactionType.SaleGst
                    : StockTransactionType.SaleNonGst;

                foreach (var exLine in exCalc.Lines)
                {
                    exchangeSale.Items.Add(new SaleItem
                    {
                        TenantId = tenantId,
                        ProductVariantId = exLine.Variant.Id,
                        ProductName = exLine.Variant.Product?.Name ?? string.Empty,
                        VariantName = exLine.Variant.VariantName,
                        SKU = exLine.Variant.SKU,
                        Barcode = exLine.Variant.PrimaryBarcode,
                        HsnCode = exLine.Variant.Product?.HsnCode,
                        UnitName = exLine.Variant.Unit?.Name ?? "Units",
                        Quantity = exLine.Quantity,
                        UnitPrice = exLine.UnitPrice,
                        UnitCost = exLine.Variant.PurchasePrice,
                        DiscountPercentage = exLine.DiscountPercentage,
                        DiscountAmount = exLine.ItemDiscount,
                        TaxRateId = exLine.Variant.TaxRateId,
                        TaxRatePercentage = exLine.RatePercentage,
                        CgstPercentage = exLine.CgstRate,
                        SgstPercentage = exLine.SgstRate,
                        IgstPercentage = exLine.IgstRate,
                        TaxableAmount = exLine.TaxableAmount,
                        CgstAmount = exLine.CgstAmount,
                        SgstAmount = exLine.SgstAmount,
                        IgstAmount = exLine.IgstAmount,
                        TotalTaxAmount = exLine.TotalTaxAmount,
                        LineTotal = exLine.LineTotal
                    });

                    await _inventoryService.StockOutAsync(
                        targetBranchId,
                        exLine.Variant.Id,
                        exLine.Quantity,
                        stockOutType,
                        exchangeInvNumber,
                        userId,
                        $"Exchange Sale: {exchangeInvNumber} (for {returnNumber})",
                        sourceDocType: "Sale",
                        sourceDocId: exchangeSale.Id,
                        sourceDocNumber: exchangeInvNumber,
                        cancellationToken: cancellationToken);
                }

                salesReturn.ExchangeAmount = exchangeTotal;
                salesReturn.ExchangeSale = exchangeSale;
                salesReturn.ExchangeInvoiceNumber = exchangeInvNumber;

                if (exchangeTotal > totalRefund)
                {
                    var balanceToCollect = exchangeTotal - totalRefund;
                    salesReturn.SettlementDirection = ReturnSettlementDirection.CollectFromCustomer;
                    salesReturn.NetSettlementAmount = balanceToCollect;

                    // Apply return credit toward new exchange invoice
                    exchangeSale.Payments.Add(new SalePayment
                    {
                        TenantId = tenantId,
                        PaymentMethod = PaymentMethodType.Other,
                        Amount = totalRefund,
                        ReferenceNumber = returnNumber,
                        Notes = $"Return credit offset from {returnNumber}"
                    });

                    decimal extraPaid = 0m;
                    if (request.RefundPaymentMethod == PaymentMethodType.Credit)
                    {
                        if (!originalSale.CustomerId.HasValue || originalSale.Customer == null)
                            throw new InvalidOperationException("A registered customer account is required to place exchange balance on Credit (Khata).");

                        if (originalSale.Customer.IsCreditBlocked)
                            throw new InvalidOperationException($"Customer '{originalSale.Customer.Name}' is blocked from credit purchases.");

                        exchangeSale.PaidAmount = totalRefund;
                        exchangeSale.BalanceDue = balanceToCollect;

                        var creditDays = originalSale.Customer.CreditDays > 0 ? originalSale.Customer.CreditDays : 30;
                        exchangeSale.DueDate = DateTime.UtcNow.AddDays(creditDays);

                        originalSale.Customer.OutstandingBalance += balanceToCollect;
                        exchangeSale.LedgerEntries.Add(new CustomerReceivableLedger
                        {
                            TenantId = tenantId,
                            CustomerId = originalSale.Customer.Id,
                            CompanyId = branch.CompanyId,
                            BranchId = targetBranchId,
                            Sale = exchangeSale,
                            SalesReturn = salesReturn,
                            EntryType = ReceivableEntryType.InvoiceDebit,
                            EntryDate = exchangeSale.InvoiceDate,
                            ReferenceNumber = exchangeInvNumber,
                            DebitAmount = balanceToCollect,
                            CreditAmount = 0m,
                            RunningBalance = originalSale.Customer.OutstandingBalance,
                            Description = $"Exchange upgrade balance due: {exchangeInvNumber} (Return {returnNumber})",
                            CreatedByUserId = userId
                        });
                    }
                    else
                    {
                        if (request.ExchangeBalancePayments != null && request.ExchangeBalancePayments.Any())
                        {
                            foreach (var p in request.ExchangeBalancePayments.Where(x => x.Amount > 0))
                            {
                                exchangeSale.Payments.Add(new SalePayment
                                {
                                    TenantId = tenantId,
                                    PaymentMethod = p.PaymentMethod,
                                    Amount = p.Amount,
                                    ReferenceNumber = p.ReferenceNumber ?? request.PaymentReference,
                                    Notes = p.Notes ?? request.PaymentDetails
                                });
                                extraPaid += p.Amount;
                            }
                        }
                        else
                        {
                            extraPaid = balanceToCollect;
                            exchangeSale.Payments.Add(new SalePayment
                            {
                                TenantId = tenantId,
                                PaymentMethod = request.RefundPaymentMethod,
                                Amount = balanceToCollect,
                                ReferenceNumber = request.PaymentReference,
                                Notes = request.PaymentDetails ?? $"Exchange difference collected ({returnNumber})"
                            });
                        }

                        var totalPaidForExchange = totalRefund + extraPaid;
                        exchangeSale.PaidAmount = totalPaidForExchange;
                        exchangeSale.ChangeGiven = totalPaidForExchange > exchangeTotal ? totalPaidForExchange - exchangeTotal : 0m;
                        exchangeSale.BalanceDue = exchangeTotal > totalPaidForExchange ? exchangeTotal - totalPaidForExchange : 0m;
                    }
                }
                else if (exchangeTotal < totalRefund)
                {
                    var excessToRefund = totalRefund - exchangeTotal;
                    salesReturn.NetSettlementAmount = excessToRefund;
                    salesReturn.SettlementDirection = request.RefundPaymentMethod == PaymentMethodType.Credit
                        ? ReturnSettlementDirection.CustomerCreditAdjustment
                        : ReturnSettlementDirection.RefundToCustomer;

                    exchangeSale.Payments.Add(new SalePayment
                    {
                        TenantId = tenantId,
                        PaymentMethod = PaymentMethodType.Other,
                        Amount = exchangeTotal,
                        ReferenceNumber = returnNumber,
                        Notes = $"Fully settled via Return Credit from {returnNumber}"
                    });
                    exchangeSale.PaidAmount = exchangeTotal;
                    exchangeSale.BalanceDue = 0m;

                    if (request.RefundPaymentMethod == PaymentMethodType.Credit && originalSale.CustomerId.HasValue)
                    {
                        await ApplyCustomerCreditReturnAsync(originalSale, salesReturn, excessToRefund, userId, targetBranchId, returnNumber, cancellationToken);
                    }
                }
                else
                {
                    salesReturn.NetSettlementAmount = 0m;
                    salesReturn.SettlementDirection = ReturnSettlementDirection.EvenExchange;

                    exchangeSale.Payments.Add(new SalePayment
                    {
                        TenantId = tenantId,
                        PaymentMethod = PaymentMethodType.Other,
                        Amount = exchangeTotal,
                        ReferenceNumber = returnNumber,
                        Notes = $"Even exchange settled against Return {returnNumber}"
                    });
                    exchangeSale.PaidAmount = exchangeTotal;
                    exchangeSale.BalanceDue = 0m;
                }

                await _context.Sales.AddAsync(exchangeSale, cancellationToken);
            }
            else
            {
                salesReturn.ExchangeAmount = 0m;
                salesReturn.NetSettlementAmount = totalRefund;
                salesReturn.SettlementDirection = request.RefundPaymentMethod == PaymentMethodType.Credit
                    ? ReturnSettlementDirection.CustomerCreditAdjustment
                    : ReturnSettlementDirection.RefundToCustomer;

                if (request.RefundPaymentMethod == PaymentMethodType.Credit && originalSale.CustomerId.HasValue)
                {
                    await ApplyCustomerCreditReturnAsync(originalSale, salesReturn, totalRefund, userId, targetBranchId, returnNumber, cancellationToken);
                }
            }

            await _context.SalesReturns.AddAsync(salesReturn, cancellationToken);
            await _context.AuditLogs.AddAsync(new AuditLog
            {
                TenantId = tenantId,
                UserId = userId,
                Action = request.SettlementType == SalesReturnSettlementType.Exchange ? "CREATE_SALES_EXCHANGE" : "CREATE_SALES_RETURN",
                EntityName = nameof(SalesReturn),
                EntityId = salesReturn.Id.ToString(),
                NewValuesJson = JsonSerializer.Serialize(new
                {
                    salesReturn.ReturnNumber,
                    salesReturn.OriginalInvoiceNumber,
                    salesReturn.ExchangeInvoiceNumber,
                    SettlementType = salesReturn.SettlementType.ToString(),
                    salesReturn.RefundAmount,
                    salesReturn.ExchangeAmount,
                    salesReturn.NetSettlementAmount,
                    PaymentMethod = salesReturn.RefundPaymentMethod.ToString(),
                    salesReturn.PaymentReference
                })
            }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetSalesReturnByIdAsync(salesReturn.Id, userId, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task ApplyCustomerCreditReturnAsync(
        Sale originalSale,
        SalesReturn salesReturn,
        decimal creditAmount,
        Guid userId,
        Guid branchId,
        string returnNumber,
        CancellationToken cancellationToken)
    {
        if (creditAmount <= 0m || !originalSale.CustomerId.HasValue)
            return;

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == originalSale.CustomerId.Value && c.TenantId == originalSale.TenantId, cancellationToken);

        if (customer != null)
        {
            if (originalSale.BalanceDue > 0)
            {
                originalSale.BalanceDue = Math.Max(0m, originalSale.BalanceDue - creditAmount);
            }

            customer.OutstandingBalance = Math.Max(0m, customer.OutstandingBalance - creditAmount);

            await _context.CustomerReceivableLedgers.AddAsync(new CustomerReceivableLedger
            {
                TenantId = originalSale.TenantId,
                CustomerId = customer.Id,
                CompanyId = originalSale.CompanyId,
                BranchId = branchId,
                SaleId = originalSale.Id,
                SalesReturn = salesReturn,
                EntryType = ReceivableEntryType.ReturnCredit,
                EntryDate = DateTime.UtcNow,
                ReferenceNumber = returnNumber,
                DebitAmount = 0m,
                CreditAmount = creditAmount,
                RunningBalance = customer.OutstandingBalance,
                Description = $"Sales Return credit: {returnNumber} for invoice {originalSale.InvoiceNumber}",
                CreatedByUserId = userId
            }, cancellationToken);
        }
    }

    public async Task<List<SalesReturnDto>> GetSalesReturnsAsync(
        Guid? companyId,
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        SalesReturnSettlementType? settlementType,
        string? search,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var query = _context.SalesReturns
            .AsNoTracking()
            .Include(r => r.Company)
            .Include(r => r.Branch)
            .Include(r => r.Customer)
            .Include(r => r.User)
            .Include(r => r.Items)
            .Include(r => r.OriginalSale)
            .Include(r => r.ExchangeSale)
                .ThenInclude(es => es!.Items)
            .Include(r => r.ExchangeSale)
                .ThenInclude(es => es!.Payments)
            .Where(r => r.TenantId == tenantId);

        if (_authService != null && userId.HasValue && userId.Value != Guid.Empty)
        {
            var authorizedBranches = await _authService.GetAuthorizedBranchIdsAsync(userId.Value, cancellationToken);
            query = query.Where(r => authorizedBranches.Contains(r.BranchId));
        }

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(r => r.CompanyId == companyId.Value || (r.Branch != null && r.Branch.CompanyId == companyId.Value));

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(r => r.BranchId == branchId.Value);

        if (fromDate.HasValue)
            query = query.Where(r => r.ReturnDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(r => r.ReturnDate <= toDate.Value);

        if (settlementType.HasValue)
            query = query.Where(r => r.SettlementType == settlementType.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(r =>
                r.ReturnNumber.ToLower().Contains(s) ||
                r.OriginalInvoiceNumber.ToLower().Contains(s) ||
                (r.ExchangeInvoiceNumber != null && r.ExchangeInvoiceNumber.ToLower().Contains(s)) ||
                r.CustomerName.ToLower().Contains(s) ||
                (r.CustomerPhone != null && r.CustomerPhone.Contains(s)) ||
                (r.OriginalSale != null && (
                    r.OriginalSale.InvoiceNumber.ToLower().Contains(s) ||
                    r.OriginalSale.CustomerName.ToLower().Contains(s) ||
                    (r.OriginalSale.CustomerPhone != null && r.OriginalSale.CustomerPhone.Contains(s)))));
        }

        var list = await query
            .OrderByDescending(r => r.ReturnDate)
            .Take(200)
            .ToListAsync(cancellationToken);

        return list.Select(r => MapSalesReturnDto(r)).ToList();
    }

    public async Task<SalesReturnDto> GetSalesReturnByIdAsync(Guid id, Guid? userId = null, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var sr = await _context.SalesReturns
            .AsNoTracking()
            .Include(r => r.Company)
            .Include(r => r.Branch)
            .Include(r => r.Customer)
            .Include(r => r.User)
            .Include(r => r.Items)
            .Include(r => r.ExchangeSale)
                .ThenInclude(s => s!.Items)
            .Include(r => r.ExchangeSale)
                .ThenInclude(s => s!.Payments)
            .Include(r => r.ExchangeSale)
                .ThenInclude(s => s!.Branch)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Sales Return {id} not found.");

        if (sr.Branch != null && sr.Branch.CompanyId != Guid.Empty && sr.Branch.Company == null)
        {
            sr.Branch.Company = await _context.Companies.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == sr.Branch.CompanyId, cancellationToken);
        }

        if (_authService != null && userId.HasValue && userId.Value != Guid.Empty)
        {
            var authorizedBranches = await _authService.GetAuthorizedBranchIdsAsync(userId.Value, cancellationToken);
            if (!authorizedBranches.Contains(sr.BranchId))
                throw new UnauthorizedAccessException("Access denied: unauthorized branch sales return access.");
        }

        var dto = MapSalesReturnDto(sr);
        dto.OriginalSale = await GetSaleByIdAsync(sr.OriginalSaleId, cancellationToken);
        dto.OriginalInvoiceDate = dto.OriginalSale.InvoiceDate;
        dto.OriginalInvoiceTotal = dto.OriginalSale.GrandTotal;
        if (string.IsNullOrWhiteSpace(dto.CustomerGstin))
            dto.CustomerGstin = dto.OriginalSale.CustomerGstin;
        if (string.IsNullOrWhiteSpace(dto.CustomerBillingAddress))
            dto.CustomerBillingAddress = dto.OriginalSale.CustomerBillingAddress ?? dto.OriginalSale.CustomerAddress;
        return dto;
    }

    // ==========================================
    // CUSTOMER MANAGEMENT
    // ==========================================

    public async Task<List<CustomerDto>> GetCustomersAsync(string? search, CancellationToken cancellationToken = default)
    {
        var query = _context.Customers.Where(c => c.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(x =>
                x.Name.ToLower().Contains(s) ||
                (x.LegalName != null && x.LegalName.ToLower().Contains(s)) ||
                (x.TradeName != null && x.TradeName.ToLower().Contains(s)) ||
                x.Phone.Contains(s) ||
                (x.GSTIN != null && x.GSTIN.ToLower().Contains(s)));
        }

        var list = await query.OrderBy(c => c.Name).Take(50).ToListAsync(cancellationToken);

        return list.Select(CustomerMapper.MapToDto).ToList();
    }

    public async Task<CustomerDto> GetCustomerByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var c = await _context.Customers.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {id} not found.");

        return CustomerMapper.MapToDto(c);
    }

    public async Task<CustomerDto> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var count = await _context.Customers.CountAsync(cancellationToken);
        var code = string.IsNullOrWhiteSpace(request.Code) ? $"CUST-{(count + 1):D4}" : request.Code.Trim().ToUpper();
        var primaryBilling = !string.IsNullOrWhiteSpace(request.BillingAddress)
            ? request.BillingAddress.Trim()
            : request.Address?.Trim();

        var customer = new Customer
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty ? request.CompanyId.Value : null,
            Code = code,
            Name = request.Name.Trim(),
            LegalName = request.LegalName?.Trim(),
            TradeName = request.TradeName?.Trim(),
            CustomerType = request.CustomerType == 0
                ? (!string.IsNullOrWhiteSpace(request.GSTIN) ? CustomerType.RegisteredB2B : CustomerType.UnregisteredRetail)
                : request.CustomerType,
            ContactPerson = request.ContactPerson?.Trim(),
            Phone = request.Phone.Trim(),
            Email = request.Email?.Trim(),
            GSTIN = request.GSTIN?.Trim().ToUpper(),
            RegisteredAddress = request.RegisteredAddress?.Trim(),
            Address = primaryBilling,
            DeliveryAddress = request.DeliveryAddress?.Trim(),
            District = request.District?.Trim(),
            City = request.City?.Trim(),
            State = request.State?.Trim(),
            StateCode = request.StateCode?.Trim(),
            Pincode = request.Pincode?.Trim(),
            CreditLimit = request.CreditLimit,
            CreditDays = request.CreditDays > 0 ? request.CreditDays : 30,
            IsCreditBlocked = request.IsCreditBlocked,
            OutstandingBalance = 0m,
            IsActive = true
        };

        await _context.Customers.AddAsync(customer, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetCustomerByIdAsync(customer.Id, cancellationToken);
    }

    // ==========================================
    // SEQUENCE & INVOICE NUMBER GENERATOR
    // ==========================================

    private async Task<string> GenerateNextInvoiceNumberAsync(
        Guid tenantId,
        Branch branch,
        DocumentType documentType,
        CancellationToken cancellationToken)
    {
        var currentYear = DateTime.UtcNow.Year;
        var nextYear = (currentYear + 1) % 100;
        var financialYear = $"{currentYear}-{nextYear:D2}";

        var sequence = await _context.InvoiceSequences
            .FirstOrDefaultAsync(s => s.TenantId == tenantId &&
                                      s.BranchId == branch.Id &&
                                      s.DocumentType == documentType &&
                                      s.FinancialYear == financialYear,
                                 cancellationToken);

        var prefix = branch.InvoicePrefix;
        if (documentType == DocumentType.SalesReturnNote)
        {
            var brCode = string.IsNullOrWhiteSpace(branch.BranchCode) ? "BR" : branch.BranchCode.Trim().ToUpperInvariant();
            prefix = $"SR-{brCode}";
        }
        else if (string.IsNullOrWhiteSpace(prefix))
        {
            prefix = documentType == DocumentType.GstTaxInvoice ? "INV" : "MEMO";
        }
        else if (documentType == DocumentType.NonGstRetailBill)
        {
            prefix = $"{prefix}/MEMO";
        }

        if (sequence == null)
        {
            sequence = new InvoiceSequence
            {
                TenantId = tenantId,
                CompanyId = branch.CompanyId,
                BranchId = branch.Id,
                DocumentType = documentType,
                Prefix = prefix,
                FinancialYear = financialYear,
                CurrentNumber = 1
            };
            await _context.InvoiceSequences.AddAsync(sequence, cancellationToken);
        }
        else
        {
            if (sequence.CompanyId == null && branch.CompanyId != Guid.Empty)
            {
                sequence.CompanyId = branch.CompanyId;
            }
            sequence.CurrentNumber += 1;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return $"{sequence.Prefix}/{sequence.FinancialYear}/{sequence.CurrentNumber:D4}";
    }

    // ==========================================
    // MAPPER
    // ==========================================

    private static SaleDto MapSaleDto(Sale s)
    {
        var branch = s.Branch;
        var company = s.Company ?? branch?.Company;

        var companyLegalName = !string.IsNullOrWhiteSpace(s.SellerLegalName)
            ? s.SellerLegalName
            : (!string.IsNullOrWhiteSpace(company?.LegalName)
                ? company.LegalName
                : (!string.IsNullOrWhiteSpace(branch?.Name) ? branch.Name : string.Empty));

        var companyTradeName = !string.IsNullOrWhiteSpace(s.SellerTradeName)
            ? s.SellerTradeName
            : (!string.IsNullOrWhiteSpace(company?.TradeName)
                ? company.TradeName
                : (!string.IsNullOrWhiteSpace(branch?.Name) ? branch.Name : string.Empty));

        var companyGstin = !string.IsNullOrWhiteSpace(s.SellerGstin)
            ? s.SellerGstin
            : (company?.GSTIN ?? string.Empty);

        var companyPan = company?.PAN ?? string.Empty;

        var companyAddress = company != null && !string.IsNullOrWhiteSpace(company.AddressLine1)
            ? string.Join(", ", new[] { company.AddressLine1, company.AddressLine2, company.City, company.State, company.Pincode }.Where(x => !string.IsNullOrWhiteSpace(x)))
            : (!string.IsNullOrWhiteSpace(s.SellerAddress) ? s.SellerAddress : string.Empty);

        var companyPhone = company?.Phone ?? s.SellerPhone ?? string.Empty;
        var companyEmail = company?.Email ?? s.SellerEmail ?? string.Empty;
        var companyStateCode = !string.IsNullOrWhiteSpace(s.SellerStateCode) ? s.SellerStateCode : (company?.StateCode ?? branch?.StateCode ?? "33");

        var branchAddress = branch != null
            ? string.Join(", ", new[] { branch.AddressLine1, branch.AddressLine2 }.Where(x => !string.IsNullOrWhiteSpace(x)))
            : string.Empty;

        var returnItemsList = s.Returns?.SelectMany(r => r.Items).ToList() ?? new List<SalesReturnItem>();
        var totalReturnedAmount = s.Returns?.Sum(r => r.RefundAmount) ?? 0m;
        var sumLineTotals = s.Items.Sum(x => x.LineTotal);
        var billDiscountRatio = (s.BillDiscountAmount > 0 && sumLineTotals > 0) ? (s.BillDiscountAmount / sumLineTotals) : 0m;

        return new SaleDto
        {
            Id = s.Id,
            CompanyId = s.CompanyId ?? branch?.CompanyId,
            BranchId = s.BranchId,
            BranchName = branch?.Name ?? string.Empty,
            BranchCode = branch?.BranchCode ?? string.Empty,
            BranchAddress = branchAddress,
            BranchCity = branch?.City ?? string.Empty,
            BranchState = branch?.State ?? string.Empty,
            BranchStateCode = branch?.StateCode ?? string.Empty,
            BranchPincode = branch?.Pincode ?? string.Empty,
            BranchPhone = branch?.Phone ?? string.Empty,
            BranchEmail = branch?.Email ?? string.Empty,

            CompanyLegalName = companyLegalName,
            CompanyTradeName = companyTradeName,
            CompanyGstin = companyGstin,
            CompanyPan = companyPan,
            CompanyAddress = companyAddress,
            CompanyPhone = companyPhone,
            CompanyEmail = companyEmail,
            CompanyStateCode = companyStateCode,

            CounterId = s.CounterId,
            CounterName = s.Counter?.Name,
            UserId = s.UserId ?? Guid.Empty,
            CashierName = s.User?.FullName ?? s.User?.Username ?? "Cashier",
            CustomerId = s.CustomerId,
            CustomerName = s.CustomerName,
            CustomerLegalName = s.CustomerLegalName,
            CustomerTradeName = s.CustomerTradeName,
            CustomerPhone = s.CustomerPhone,
            CustomerGstin = s.CustomerGstin,
            CustomerAddress = s.CustomerAddress,
            CustomerBillingAddress = s.CustomerBillingAddress,
            CustomerDeliveryAddress = s.CustomerDeliveryAddress,
            CustomerVerificationStatusSnapshot = s.CustomerVerificationStatusSnapshot,
            InvoiceNumber = s.InvoiceNumber,
            DocumentType = s.DocumentType,
            DocumentTypeName = s.DocumentType == DocumentType.GstTaxInvoice ? "GST Tax Invoice" : "Retail Cash Memo",
            InvoiceDate = s.InvoiceDate,
            Status = s.Status,
            StatusName = s.Status.ToString(),
            SubTotal = s.SubTotal,
            ItemDiscountTotal = s.ItemDiscountTotal,
            BillDiscountPercentage = s.BillDiscountPercentage,
            BillDiscountAmount = s.BillDiscountAmount,
            TotalDiscountAmount = s.TotalDiscountAmount,
            TaxableAmount = s.TaxableAmount,
            CgstAmount = s.CgstAmount,
            SgstAmount = s.SgstAmount,
            IgstAmount = s.IgstAmount,
            TotalTaxAmount = s.TotalTaxAmount,
            RoundOffAmount = s.RoundOffAmount,
            GrandTotal = s.GrandTotal,
            PaidAmount = s.PaidAmount,
            ChangeGiven = s.ChangeGiven,
            BalanceDue = s.BalanceDue,
            AllocatedAmount = s.PaymentAllocations?.Where(a => !a.IsReversed).Sum(a => a.AllocatedAmount) ?? 0m,
            RemainingBalanceDue = s.BalanceDue,
            DueDate = s.DueDate,
            IsCreditLimitOverridden = s.IsCreditLimitOverridden,
            CreditLimitOverrideUserId = s.CreditLimitOverrideUserId,
            CreditLimitOverrideReason = s.CreditLimitOverrideReason,
            CreditLimitOverrideAt = s.CreditLimitOverrideAt,
            PrimaryPaymentMethod = s.PrimaryPaymentMethod,
            PrimaryPaymentMethodName = s.PrimaryPaymentMethod.ToString(),
            Notes = s.Notes,
            EWayBillNumber = s.EWayBillNumber,
            VehicleDetails = s.VehicleDetails,
            CancelledAt = s.CancelledAt,
            CancellationReason = s.CancellationReason,
            ReturnedAmount = totalReturnedAmount,
            NetActiveTotal = Math.Max(0m, s.GrandTotal - totalReturnedAmount),
            Items = s.Items.Select(i =>
            {
                var matchedRets = returnItemsList.Where(ri =>
                    ri.SaleItemId == i.Id || (!ri.SaleItemId.HasValue && ri.ProductVariantId == i.ProductVariantId)).ToList();
                var retQty = matchedRets.Sum(ri => ri.Quantity);
                var retAmt = matchedRets.Sum(ri => ri.RefundAmount);
                var netLine = Math.Round(i.LineTotal * (1m - billDiscountRatio), 2);
                var netUnit = i.Quantity > 0 ? Math.Round(netLine / i.Quantity, 2) : i.UnitPrice;

                return new SaleItemDto
                {
                    Id = i.Id,
                    ProductVariantId = i.ProductVariantId,
                    ProductName = i.ProductName,
                    VariantName = i.VariantName,
                    SKU = i.SKU,
                    Barcode = i.Barcode,
                    HsnCode = i.HsnCode,
                    UnitName = i.UnitName,
                    Quantity = i.Quantity,
                    ReturnedQuantity = retQty,
                    ReturnedAmount = retAmt,
                    RemainingReturnableQuantity = Math.Max(0m, i.Quantity - retQty),
                    NetUnitRefundPrice = netUnit,
                    UnitPrice = i.UnitPrice,
                    DiscountPercentage = i.DiscountPercentage,
                    DiscountAmount = i.DiscountAmount,
                    TaxRatePercentage = i.TaxRatePercentage,
                    CgstPercentage = i.CgstPercentage,
                    SgstPercentage = i.SgstPercentage,
                    IgstPercentage = i.IgstPercentage,
                    TaxableAmount = i.TaxableAmount,
                    CgstAmount = i.CgstAmount,
                    SgstAmount = i.SgstAmount,
                    IgstAmount = i.IgstAmount,
                    TotalTaxAmount = i.TotalTaxAmount,
                    LineTotal = i.LineTotal
                };
            }).ToList(),
            Payments = s.Payments.Select(p => new SalePaymentDto
            {
                Id = p.Id,
                PaymentMethod = p.PaymentMethod,
                PaymentMethodName = p.PaymentMethod.ToString(),
                Amount = p.Amount,
                ReferenceNumber = p.ReferenceNumber,
                Notes = p.Notes
            }).ToList(),
            Returns = s.Returns?.OrderByDescending(r => r.ReturnDate).Select(MapSalesReturnSummaryDto).ToList() ?? new List<SalesReturnSummaryDto>()
        };
    }

    private static SalesReturnSummaryDto MapSalesReturnSummaryDto(SalesReturn r)
    {
        return new SalesReturnSummaryDto
        {
            Id = r.Id,
            ReturnNumber = r.ReturnNumber,
            ReturnDate = r.ReturnDate,
            SettlementType = r.SettlementType,
            SettlementTypeName = r.SettlementType == SalesReturnSettlementType.Exchange ? "Product Exchange" : "Refund",
            RefundAmount = r.RefundAmount,
            ExchangeAmount = r.ExchangeAmount,
            NetSettlementAmount = r.NetSettlementAmount,
            SettlementDirection = r.SettlementDirection,
            SettlementDirectionName = r.SettlementDirection switch
            {
                ReturnSettlementDirection.CollectFromCustomer => "Collected from Customer",
                ReturnSettlementDirection.EvenExchange => "Even Exchange",
                ReturnSettlementDirection.CustomerCreditAdjustment => "Credited to Customer Khata",
                _ => "Refunded to Customer"
            },
            RefundPaymentMethod = r.RefundPaymentMethod,
            RefundPaymentMethodName = r.RefundPaymentMethod.ToString(),
            PaymentReference = r.PaymentReference,
            PaymentDetails = r.PaymentDetails,
            ExchangeSaleId = r.ExchangeSaleId,
            ExchangeInvoiceNumber = r.ExchangeInvoiceNumber,
            Reason = r.Reason,
            Items = r.Items.Select(ri => new SalesReturnItemDto
            {
                Id = ri.Id,
                SaleItemId = ri.SaleItemId,
                ProductVariantId = ri.ProductVariantId,
                ProductName = ri.ProductName,
                VariantName = ri.VariantName,
                SKU = ri.SKU,
                HsnCode = ri.HsnCode,
                UnitName = ri.UnitName,
                Quantity = ri.Quantity,
                UnitPrice = ri.UnitPrice,
                TaxRatePercentage = ri.TaxRatePercentage,
                TaxableAmount = ri.TaxableAmount,
                CgstAmount = ri.CgstAmount,
                SgstAmount = ri.SgstAmount,
                IgstAmount = ri.IgstAmount,
                TotalTaxAmount = ri.TotalTaxAmount,
                RefundAmount = ri.RefundAmount
            }).ToList()
        };
    }

    private static SalesReturnDto MapSalesReturnDto(SalesReturn r)
    {
        var branch = r.Branch ?? r.OriginalSale?.Branch;
        var company = r.Company ?? branch?.Company ?? r.OriginalSale?.Company;

        var companyLegalName = !string.IsNullOrWhiteSpace(r.OriginalSale?.SellerLegalName)
            ? r.OriginalSale.SellerLegalName
            : (company?.LegalName ?? branch?.Name ?? string.Empty);
        var companyTradeName = !string.IsNullOrWhiteSpace(r.OriginalSale?.SellerTradeName)
            ? r.OriginalSale.SellerTradeName
            : (company?.TradeName ?? branch?.Name ?? string.Empty);

        var branchAddress = branch != null
            ? string.Join(", ", new[] { branch.AddressLine1, branch.AddressLine2 }.Where(x => !string.IsNullOrWhiteSpace(x)))
            : string.Empty;

        var summary = MapSalesReturnSummaryDto(r);

        return new SalesReturnDto
        {
            Id = summary.Id,
            ReturnNumber = summary.ReturnNumber,
            ReturnDate = summary.ReturnDate,
            SettlementType = summary.SettlementType,
            SettlementTypeName = summary.SettlementTypeName,
            RefundAmount = summary.RefundAmount,
            ExchangeAmount = summary.ExchangeAmount,
            NetSettlementAmount = summary.NetSettlementAmount,
            SettlementDirection = summary.SettlementDirection,
            SettlementDirectionName = summary.SettlementDirectionName,
            RefundPaymentMethod = summary.RefundPaymentMethod,
            RefundPaymentMethodName = summary.RefundPaymentMethodName,
            PaymentReference = summary.PaymentReference,
            PaymentDetails = summary.PaymentDetails,
            ExchangeSaleId = summary.ExchangeSaleId,
            ExchangeInvoiceNumber = summary.ExchangeInvoiceNumber,
            Reason = summary.Reason,
            Items = summary.Items,

            CompanyId = r.CompanyId ?? branch?.CompanyId,
            CompanyLegalName = companyLegalName,
            CompanyTradeName = companyTradeName,
            CompanyGstin = r.OriginalSale?.SellerGstin ?? company?.GSTIN,
            CompanyAddress = r.OriginalSale?.SellerAddress ?? company?.AddressLine1,
            CompanyPhone = r.OriginalSale?.SellerPhone ?? company?.Phone,
            CompanyEmail = r.OriginalSale?.SellerEmail ?? company?.Email,

            BranchId = r.BranchId,
            BranchName = branch?.Name ?? string.Empty,
            BranchCode = branch?.BranchCode,
            BranchAddress = branchAddress,
            BranchCity = branch?.City,
            BranchState = branch?.State,
            BranchStateCode = branch?.StateCode,
            BranchPhone = branch?.Phone,
            BranchEmail = branch?.Email,

            OriginalSaleId = r.OriginalSaleId,
            OriginalInvoiceNumber = !string.IsNullOrWhiteSpace(r.OriginalInvoiceNumber)
                ? r.OriginalInvoiceNumber
                : (r.OriginalSale?.InvoiceNumber ?? string.Empty),
            OriginalInvoiceDate = r.OriginalSale?.InvoiceDate ?? r.ReturnDate,
            OriginalInvoiceTotal = r.OriginalSale?.GrandTotal ?? 0m,
            CustomerId = r.CustomerId ?? r.OriginalSale?.CustomerId,
            CustomerName = !string.IsNullOrWhiteSpace(r.CustomerName)
                ? r.CustomerName
                : (r.OriginalSale?.CustomerName ?? "Walk-in Customer"),
            CustomerPhone = r.CustomerPhone ?? r.OriginalSale?.CustomerPhone,
            CustomerGstin = r.OriginalSale?.CustomerGstin ?? r.Customer?.GSTIN,
            CustomerBillingAddress = r.OriginalSale?.CustomerBillingAddress ?? r.OriginalSale?.CustomerAddress,
            ProcessedByName = r.User?.FullName ?? r.User?.Username ?? "Cashier",

            ReturnItemsTaxable = r.ReturnItemsTaxable,
            ReturnItemsCgst = r.ReturnItemsCgst,
            ReturnItemsSgst = r.ReturnItemsSgst,
            ReturnItemsIgst = r.ReturnItemsIgst,
            ReturnItemsTotalTax = r.ReturnItemsTotalTax,

            OriginalSale = r.OriginalSale != null ? MapSaleDto(r.OriginalSale) : null,
            ExchangeSale = r.ExchangeSale != null ? MapSaleDto(r.ExchangeSale) : null
        };
    }
}
