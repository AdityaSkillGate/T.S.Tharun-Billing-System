using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class PurchaseService : IPurchaseService
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;
    private readonly IInventoryService _inventoryService;

    public PurchaseService(
        AppDbContext context,
        ICurrentTenantService currentTenantService,
        IInventoryService inventoryService)
    {
        _context = context;
        _currentTenantService = currentTenantService;
        _inventoryService = inventoryService;
    }

    private Guid RequireTenantId()
    {
        return _currentTenantService.TenantId 
            ?? throw new UnauthorizedAccessException("Tenant context is required for purchase operations.");
    }

    // ==========================================
    // SUPPLIERS
    // ==========================================

    public async Task<List<SupplierDto>> GetSuppliersAsync(
        string? search,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Suppliers
            .Include(s => s.Contacts)
            .AsQueryable();

        if (activeOnly)
            query = query.Where(s => s.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(x =>
                x.Name.ToLower().Contains(s) ||
                x.Code.ToLower().Contains(s) ||
                (x.GSTIN != null && x.GSTIN.ToLower().Contains(s)) ||
                x.Phone.Contains(s));
        }

        var suppliers = await query.OrderBy(s => s.Name).ToListAsync(cancellationToken);

        return suppliers.Select(MapSupplierDto).ToList();
    }

    public async Task<SupplierDto> GetSupplierByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .Include(s => s.Contacts)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {id} not found.");

        return MapSupplierDto(supplier);
    }

    public async Task<SupplierDto> CreateSupplierAsync(
        CreateSupplierRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var existing = await _context.Suppliers
            .AnyAsync(s => s.Code == request.Code, cancellationToken);

        if (existing)
            throw new InvalidOperationException($"Supplier with code '{request.Code}' already exists.");

        var supplier = new Supplier
        {
            TenantId = tenantId,
            Code = request.Code.Trim().ToUpper(),
            Name = request.Name.Trim(),
            GSTIN = request.GSTIN?.Trim().ToUpper(),
            Phone = request.Phone.Trim(),
            Email = request.Email?.Trim(),
            Address = request.Address?.Trim(),
            City = request.City?.Trim(),
            State = request.State?.Trim(),
            Pincode = request.Pincode?.Trim(),
            CreditPeriodDays = request.CreditPeriodDays,
            CreditLimit = request.CreditLimit,
            OutstandingBalance = 0m,
            IsActive = true
        };

        if (request.Contacts != null && request.Contacts.Any())
        {
            foreach (var c in request.Contacts)
            {
                supplier.Contacts.Add(new SupplierContact
                {
                    TenantId = tenantId,
                    ContactPerson = c.ContactPerson.Trim(),
                    Designation = c.Designation?.Trim(),
                    Phone = c.Phone.Trim(),
                    Email = c.Email?.Trim()
                });
            }
        }

        await _context.Suppliers.AddAsync(supplier, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapSupplierDto(supplier);
    }

    public async Task<SupplierDto> UpdateSupplierAsync(
        Guid id,
        UpdateSupplierRequest request,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _context.Suppliers
            .Include(s => s.Contacts)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {id} not found.");

        supplier.Name = request.Name.Trim();
        supplier.GSTIN = request.GSTIN?.Trim().ToUpper();
        supplier.Phone = request.Phone.Trim();
        supplier.Email = request.Email?.Trim();
        supplier.Address = request.Address?.Trim();
        supplier.City = request.City?.Trim();
        supplier.State = request.State?.Trim();
        supplier.Pincode = request.Pincode?.Trim();
        supplier.CreditPeriodDays = request.CreditPeriodDays;
        supplier.CreditLimit = request.CreditLimit;
        supplier.IsActive = request.IsActive;

        await _context.SaveChangesAsync(cancellationToken);
        return MapSupplierDto(supplier);
    }

    public async Task<SupplierPaymentDto> RecordSupplierPaymentAsync(
        RecordSupplierPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Amount <= 0)
            throw new ArgumentException("Payment amount must be greater than zero.", nameof(request.Amount));

        var tenantId = RequireTenantId();

        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == request.SupplierId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {request.SupplierId} not found.");

        var count = await _context.SupplierPayments.CountAsync(cancellationToken);
        var paymentNumber = $"PAY-{DateTime.UtcNow:yyyyMMdd}-{(count + 1):D4}";

        Guid companyId = Guid.Empty;
        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            var branch = await _context.Branches.FirstOrDefaultAsync(b => b.Id == request.BranchId.Value, cancellationToken);
            if (branch != null) companyId = branch.CompanyId;
        }
        if (companyId == Guid.Empty)
        {
            var firstComp = await _context.Companies.FirstOrDefaultAsync(cancellationToken);
            if (firstComp != null) companyId = firstComp.Id;
        }

        var payment = new SupplierPayment
        {
            TenantId = tenantId,
            CompanyId = companyId,
            SupplierId = request.SupplierId,
            BranchId = request.BranchId,
            PaymentNumber = paymentNumber,
            PaymentDate = DateTime.UtcNow,
            Amount = request.Amount,
            AllocatedAmount = 0m,
            UnallocatedAmount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            ReferenceNumber = request.ReferenceNumber,
            Notes = request.Notes,
            Status = SupplierPaymentStatus.Active
        };

        supplier.OutstandingBalance -= request.Amount;

        await _context.SupplierPayments.AddAsync(payment, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new SupplierPaymentDto
        {
            Id = payment.Id,
            SupplierId = supplier.Id,
            SupplierName = supplier.Name,
            CompanyId = payment.CompanyId,
            PaymentNumber = payment.PaymentNumber,
            PaymentDate = payment.PaymentDate,
            Amount = payment.Amount,
            AllocatedAmount = payment.AllocatedAmount,
            UnallocatedAmount = payment.UnallocatedAmount,
            PaymentMethod = payment.PaymentMethod,
            PaymentMethodName = payment.PaymentMethod.ToString(),
            ReferenceNumber = payment.ReferenceNumber,
            Notes = payment.Notes,
            Status = payment.Status,
            StatusName = payment.Status.ToString()
        };
    }

    public async Task<List<SupplierPaymentDto>> GetSupplierPaymentsAsync(
        Guid? supplierId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SupplierPayments
            .Include(p => p.Supplier)
            .AsQueryable();

        if (supplierId.HasValue && supplierId.Value != Guid.Empty)
            query = query.Where(p => p.SupplierId == supplierId.Value);

        var list = await query.OrderByDescending(p => p.PaymentDate).ToListAsync(cancellationToken);

        return list.Select(p => new SupplierPaymentDto
        {
            Id = p.Id,
            SupplierId = p.SupplierId,
            SupplierName = p.Supplier?.Name ?? string.Empty,
            CompanyId = p.CompanyId,
            PaymentNumber = p.PaymentNumber,
            PaymentDate = p.PaymentDate,
            Amount = p.Amount,
            AllocatedAmount = p.AllocatedAmount,
            UnallocatedAmount = p.UnallocatedAmount,
            PaymentMethod = p.PaymentMethod,
            PaymentMethodName = p.PaymentMethod.ToString(),
            ReferenceNumber = p.ReferenceNumber,
            Notes = p.Notes,
            Status = p.Status,
            StatusName = p.Status.ToString()
        }).ToList();
    }

    // ==========================================
    // PURCHASE ORDERS
    // ==========================================

    public async Task<List<PurchaseOrderDto>> GetPurchaseOrdersAsync(
        Guid? branchId,
        PurchaseOrderStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _context.PurchaseOrders
            .Include(p => p.Branch)
            .Include(p => p.Supplier)
            .Include(p => p.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .Include(p => p.Items)
                .ThenInclude(i => i.TaxRate)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(p => p.BranchId == branchId.Value);

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        var list = await query.OrderByDescending(p => p.OrderDate).ToListAsync(cancellationToken);

        return list.Select(MapPurchaseOrderDto).ToList();
    }

    public async Task<PurchaseOrderDto> GetPurchaseOrderByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var po = await _context.PurchaseOrders
            .Include(p => p.Branch)
            .Include(p => p.Supplier)
            .Include(p => p.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .Include(p => p.Items)
                .ThenInclude(i => i.TaxRate)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase order {id} not found.");

        return MapPurchaseOrderDto(po);
    }

    public async Task<PurchaseOrderDto> CreatePurchaseOrderAsync(
        CreatePurchaseOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var count = await _context.PurchaseOrders.CountAsync(cancellationToken);
        var orderNumber = $"PO-{DateTime.UtcNow:yyyyMMdd}-{(count + 1):D4}";

        var po = new PurchaseOrder
        {
            TenantId = tenantId,
            BranchId = request.BranchId,
            SupplierId = request.SupplierId,
            OrderNumber = orderNumber,
            OrderDate = DateTime.UtcNow,
            ExpectedDeliveryDate = request.ExpectedDeliveryDate,
            Status = PurchaseOrderStatus.Draft,
            Notes = request.Notes
        };

        decimal subtotal = 0m;
        decimal totalTax = 0m;

        foreach (var itemReq in request.Items)
        {
            var lineTax = 0m;
            if (itemReq.TaxRateId.HasValue)
            {
                var taxRate = await _context.TaxRates.FindAsync(new object[] { itemReq.TaxRateId.Value }, cancellationToken);
                if (taxRate != null)
                {
                    lineTax = Math.Round((itemReq.OrderedQuantity * itemReq.UnitCost) * (taxRate.RatePercentage / 100m), 2);
                }
            }

            var lineSubtotal = itemReq.OrderedQuantity * itemReq.UnitCost;
            var lineTotal = lineSubtotal + lineTax;

            subtotal += lineSubtotal;
            totalTax += lineTax;

            po.Items.Add(new PurchaseOrderItem
            {
                TenantId = tenantId,
                ProductVariantId = itemReq.ProductVariantId,
                OrderedQuantity = itemReq.OrderedQuantity,
                ReceivedQuantity = 0m,
                UnitCost = itemReq.UnitCost,
                TaxRateId = itemReq.TaxRateId,
                TaxAmount = lineTax,
                LineTotal = lineTotal
            });
        }

        po.SubTotal = subtotal;
        po.TaxAmount = totalTax;
        po.DiscountAmount = 0m;
        po.TotalAmount = subtotal + totalTax;

        await _context.PurchaseOrders.AddAsync(po, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetPurchaseOrderByIdAsync(po.Id, cancellationToken);
    }

    public async Task<PurchaseOrderDto> ApprovePurchaseOrderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var po = await _context.PurchaseOrders.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase order {id} not found.");

        if (po.Status != PurchaseOrderStatus.Draft)
            throw new InvalidOperationException($"Cannot approve purchase order with status '{po.Status}'.");

        po.Status = PurchaseOrderStatus.Approved;
        await _context.SaveChangesAsync(cancellationToken);

        return await GetPurchaseOrderByIdAsync(id, cancellationToken);
    }

    // ==========================================
    // PURCHASE RECEIPTS (INWARD GOODS & STOCK IN)
    // ==========================================

    public async Task<List<PurchaseReceiptDto>> GetPurchaseReceiptsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.PurchaseReceipts
            .Include(r => r.Branch)
            .Include(r => r.Supplier)
            .Include(r => r.PurchaseOrder)
            .Include(r => r.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(r => r.BranchId == branchId.Value);

        var list = await query.OrderByDescending(r => r.ReceiptDate).ToListAsync(cancellationToken);

        return list.Select(MapPurchaseReceiptDto).ToList();
    }

    public async Task<PurchaseReceiptDto> GetPurchaseReceiptByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var r = await _context.PurchaseReceipts
            .Include(r => r.Branch)
            .Include(r => r.Supplier)
            .Include(r => r.PurchaseOrder)
            .Include(r => r.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase receipt {id} not found.");

        return MapPurchaseReceiptDto(r);
    }

    public async Task<PurchaseReceiptDto> CreatePurchaseReceiptAsync(
        CreatePurchaseReceiptRequest request,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == request.SupplierId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {request.SupplierId} not found.");

        var count = await _context.PurchaseReceipts.CountAsync(cancellationToken);
        var receiptNumber = $"REC-{DateTime.UtcNow:yyyyMMdd}-{(count + 1):D4}";

        var receipt = new PurchaseReceipt
        {
            TenantId = tenantId,
            BranchId = request.BranchId,
            SupplierId = request.SupplierId,
            PurchaseOrderId = request.PurchaseOrderId,
            ReceiptNumber = receiptNumber,
            SupplierInvoiceNumber = request.SupplierInvoiceNumber,
            ReceiptDate = DateTime.UtcNow,
            Status = PurchaseReceiptStatus.Received,
            Notes = request.Notes
        };

        decimal subtotal = 0m;
        decimal totalTax = 0m;

        PurchaseOrder? po = null;
        if (request.PurchaseOrderId.HasValue)
        {
            po = await _context.PurchaseOrders
                .Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.Id == request.PurchaseOrderId.Value, cancellationToken);
        }

        foreach (var itemReq in request.Items)
        {
            var lineTax = 0m;
            if (itemReq.TaxRateId.HasValue)
            {
                var taxRate = await _context.TaxRates.FindAsync(new object[] { itemReq.TaxRateId.Value }, cancellationToken);
                if (taxRate != null)
                {
                    lineTax = Math.Round((itemReq.ReceivedQuantity * itemReq.UnitCost) * (taxRate.RatePercentage / 100m), 2);
                }
            }

            var lineSubtotal = itemReq.ReceivedQuantity * itemReq.UnitCost;
            var lineTotal = lineSubtotal + lineTax;

            subtotal += lineSubtotal;
            totalTax += lineTax;

            receipt.Items.Add(new PurchaseReceiptItem
            {
                TenantId = tenantId,
                ProductVariantId = itemReq.ProductVariantId,
                BatchNumber = itemReq.BatchNumber,
                ExpiryDate = itemReq.ExpiryDate,
                ReceivedQuantity = itemReq.ReceivedQuantity,
                UnitCost = itemReq.UnitCost,
                TaxRateId = itemReq.TaxRateId,
                TaxAmount = lineTax,
                LineTotal = lineTotal
            });

            // Update PO item received quantity if linked
            if (po != null)
            {
                var poItem = po.Items.FirstOrDefault(i => i.ProductVariantId == itemReq.ProductVariantId);
                if (poItem != null)
                {
                    poItem.ReceivedQuantity += itemReq.ReceivedQuantity;
                }
            }

            // Execute Stock-In into BranchStock & StockTransaction audit ledger
            await _inventoryService.StockInAsync(
                request.BranchId,
                itemReq.ProductVariantId,
                itemReq.ReceivedQuantity,
                StockTransactionType.PurchaseReceipt,
                receiptNumber,
                userId,
                $"Purchase receipt {receiptNumber} from {supplier.Name}",
                sourceDocType: "PurchaseReceipt",
                sourceDocId: receipt.Id,
                sourceDocNumber: receiptNumber,
                cancellationToken: cancellationToken);
        }

        receipt.SubTotal = subtotal;
        receipt.TaxAmount = totalTax;
        receipt.TotalAmount = subtotal + totalTax;

        // Update PO overall status if linked
        if (po != null)
        {
            var allReceived = po.Items.All(i => i.ReceivedQuantity >= i.OrderedQuantity);
            po.Status = allReceived ? PurchaseOrderStatus.Received : PurchaseOrderStatus.PartiallyReceived;
        }

        // Add to supplier outstanding balance
        supplier.OutstandingBalance += receipt.TotalAmount;

        await _context.PurchaseReceipts.AddAsync(receipt, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetPurchaseReceiptByIdAsync(receipt.Id, cancellationToken);
    }

    // ==========================================
    // SUPPLIER RETURNS (STOCK OUT)
    // ==========================================

    public async Task<List<SupplierReturnDto>> GetSupplierReturnsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SupplierReturns
            .Include(r => r.Branch)
            .Include(r => r.Supplier)
            .Include(r => r.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(r => r.BranchId == branchId.Value);

        var list = await query.OrderByDescending(r => r.ReturnDate).ToListAsync(cancellationToken);

        return list.Select(MapSupplierReturnDto).ToList();
    }

    public async Task<SupplierReturnDto> CreateSupplierReturnAsync(
        CreateSupplierReturnRequest request,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();

        var supplier = await _context.Suppliers
            .FirstOrDefaultAsync(s => s.Id == request.SupplierId, cancellationToken)
            ?? throw new KeyNotFoundException($"Supplier {request.SupplierId} not found.");

        var count = await _context.SupplierReturns.CountAsync(cancellationToken);
        var returnNumber = $"RET-{DateTime.UtcNow:yyyyMMdd}-{(count + 1):D4}";

        var returnDoc = new SupplierReturn
        {
            TenantId = tenantId,
            BranchId = request.BranchId,
            SupplierId = request.SupplierId,
            ReturnNumber = returnNumber,
            ReturnDate = DateTime.UtcNow,
            Reason = request.Reason,
            Status = SupplierReturnStatus.Dispatched
        };

        decimal totalAmount = 0m;

        foreach (var itemReq in request.Items)
        {
            var lineTotal = itemReq.ReturnQuantity * itemReq.UnitCost;
            totalAmount += lineTotal;

            returnDoc.Items.Add(new SupplierReturnItem
            {
                TenantId = tenantId,
                ProductVariantId = itemReq.ProductVariantId,
                ReturnQuantity = itemReq.ReturnQuantity,
                UnitCost = itemReq.UnitCost,
                LineTotal = lineTotal
            });

            // Execute Stock-Out from BranchStock & StockTransaction audit ledger
            await _inventoryService.StockOutAsync(
                request.BranchId,
                itemReq.ProductVariantId,
                itemReq.ReturnQuantity,
                StockTransactionType.SupplierReturn,
                returnNumber,
                userId,
                $"Supplier return: {request.Reason}",
                sourceDocType: "SupplierReturn",
                sourceDocId: returnDoc.Id,
                sourceDocNumber: returnNumber,
                cancellationToken: cancellationToken);
        }

        returnDoc.TotalAmount = totalAmount;

        // Reduce supplier outstanding balance
        supplier.OutstandingBalance -= totalAmount;

        await _context.SupplierReturns.AddAsync(returnDoc, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var r = await _context.SupplierReturns
            .Include(x => x.Branch)
            .Include(x => x.Supplier)
            .Include(x => x.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
            .FirstAsync(x => x.Id == returnDoc.Id, cancellationToken);

        return MapSupplierReturnDto(r);
    }

    // ==========================================
    // HELPER MAPPERS
    // ==========================================

    private static SupplierDto MapSupplierDto(Supplier s)
    {
        return new SupplierDto
        {
            Id = s.Id,
            Code = s.Code,
            Name = s.Name,
            GSTIN = s.GSTIN,
            Phone = s.Phone,
            Email = s.Email,
            Address = s.Address,
            City = s.City,
            State = s.State,
            Pincode = s.Pincode,
            CreditPeriodDays = s.CreditPeriodDays,
            CreditLimit = s.CreditLimit,
            OutstandingBalance = s.OutstandingBalance,
            IsActive = s.IsActive,
            Contacts = s.Contacts.Select(c => new SupplierContactDto
            {
                Id = c.Id,
                ContactPerson = c.ContactPerson,
                Designation = c.Designation,
                Phone = c.Phone,
                Email = c.Email
            }).ToList()
        };
    }

    private static PurchaseOrderDto MapPurchaseOrderDto(PurchaseOrder p)
    {
        return new PurchaseOrderDto
        {
            Id = p.Id,
            BranchId = p.BranchId,
            BranchName = p.Branch?.Name ?? string.Empty,
            SupplierId = p.SupplierId,
            SupplierName = p.Supplier?.Name ?? string.Empty,
            OrderNumber = p.OrderNumber,
            OrderDate = p.OrderDate,
            ExpectedDeliveryDate = p.ExpectedDeliveryDate,
            Status = p.Status,
            StatusName = p.Status.ToString(),
            SubTotal = p.SubTotal,
            TaxAmount = p.TaxAmount,
            DiscountAmount = p.DiscountAmount,
            TotalAmount = p.TotalAmount,
            Notes = p.Notes,
            Items = p.Items.Select(i => new PurchaseOrderItemDto
            {
                Id = i.Id,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductVariant?.Product?.Name ?? string.Empty,
                SKU = i.ProductVariant?.SKU ?? string.Empty,
                OrderedQuantity = i.OrderedQuantity,
                ReceivedQuantity = i.ReceivedQuantity,
                UnitCost = i.UnitCost,
                TaxRateId = i.TaxRateId,
                TaxPercentage = i.TaxRate?.RatePercentage ?? 0m,
                TaxAmount = i.TaxAmount,
                LineTotal = i.LineTotal
            }).ToList()
        };
    }

    private static PurchaseReceiptDto MapPurchaseReceiptDto(PurchaseReceipt r)
    {
        return new PurchaseReceiptDto
        {
            Id = r.Id,
            BranchId = r.BranchId,
            BranchName = r.Branch?.Name ?? string.Empty,
            SupplierId = r.SupplierId,
            SupplierName = r.Supplier?.Name ?? string.Empty,
            PurchaseOrderId = r.PurchaseOrderId,
            PurchaseOrderNumber = r.PurchaseOrder?.OrderNumber,
            ReceiptNumber = r.ReceiptNumber,
            SupplierInvoiceNumber = r.SupplierInvoiceNumber,
            ReceiptDate = r.ReceiptDate,
            Status = r.Status,
            SubTotal = r.SubTotal,
            TaxAmount = r.TaxAmount,
            TotalAmount = r.TotalAmount,
            Notes = r.Notes,
            Items = r.Items.Select(i => new PurchaseReceiptItemDto
            {
                Id = i.Id,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductVariant?.Product?.Name ?? string.Empty,
                SKU = i.ProductVariant?.SKU ?? string.Empty,
                BatchNumber = i.BatchNumber,
                ExpiryDate = i.ExpiryDate,
                ReceivedQuantity = i.ReceivedQuantity,
                UnitCost = i.UnitCost,
                TaxAmount = i.TaxAmount,
                LineTotal = i.LineTotal
            }).ToList()
        };
    }

    private static SupplierReturnDto MapSupplierReturnDto(SupplierReturn r)
    {
        return new SupplierReturnDto
        {
            Id = r.Id,
            BranchId = r.BranchId,
            BranchName = r.Branch?.Name ?? string.Empty,
            SupplierId = r.SupplierId,
            SupplierName = r.Supplier?.Name ?? string.Empty,
            ReturnNumber = r.ReturnNumber,
            ReturnDate = r.ReturnDate,
            Reason = r.Reason,
            TotalAmount = r.TotalAmount,
            Status = r.Status,
            Items = r.Items.Select(i => new SupplierReturnItemDto
            {
                Id = i.Id,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductVariant?.Product?.Name ?? string.Empty,
                SKU = i.ProductVariant?.SKU ?? string.Empty,
                ReturnQuantity = i.ReturnQuantity,
                UnitCost = i.UnitCost,
                LineTotal = i.LineTotal
            }).ToList()
        };
    }
}
