using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Audit;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class EstimateService : IEstimateService
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> SequenceLocks = new();

    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _currentTenantService;
    private readonly ICompanyBranchAuthorizationService _authService;
    private readonly ISaleService _saleService;
    private readonly IFeatureAccessService? _featureAccessService;

    public EstimateService(
        AppDbContext context,
        ICurrentTenantService currentTenantService,
        ICompanyBranchAuthorizationService authService,
        ISaleService saleService,
        IFeatureAccessService? featureAccessService = null)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _currentTenantService = currentTenantService ?? throw new ArgumentNullException(nameof(currentTenantService));
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _saleService = saleService ?? throw new ArgumentNullException(nameof(saleService));
        _featureAccessService = featureAccessService;
    }

    private Guid RequireTenantId() =>
        _currentTenantService.TenantId
        ?? throw new UnauthorizedAccessException("Tenant context is required for estimate operations.");

    private static EstimateStatus ComputeEffectiveStatus(Estimate est)
    {
        if (est.Status is EstimateStatus.Draft or EstimateStatus.Sent && est.ValidUntil.Date < DateTime.UtcNow.Date)
        {
            return EstimateStatus.Expired;
        }
        return est.Status;
    }

    public async Task<EstimatePagedResponseDto> GetEstimatesAsync(
        Guid? companyId,
        Guid? branchId,
        Guid? customerId,
        EstimateStatus? status,
        string? search,
        string? financialYear,
        DateTime? fromDate,
        DateTime? toDate,
        int page,
        int pageSize,
        string? sortBy,
        string? sortDir,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var authCompanyIds = await _authService.GetAuthorizedCompanyIdsAsync(userId, cancellationToken);
        var authBranchIds = await _authService.GetAuthorizedBranchIdsAsync(userId, cancellationToken);

        if (companyId.HasValue && companyId.Value != Guid.Empty && !authCompanyIds.Contains(companyId.Value))
            throw new UnauthorizedAccessException("Access denied: unauthorized company estimate access.");

        if (branchId.HasValue && branchId.Value != Guid.Empty && !authBranchIds.Contains(branchId.Value))
            throw new UnauthorizedAccessException("Access denied: unauthorized branch estimate access.");

        var query = _context.Estimates
            .AsNoTracking()
            .Include(e => e.Company)
            .Include(e => e.Branch)
            .Where(e => e.TenantId == tenantId && authBranchIds.Contains(e.BranchId));

        if (companyId.HasValue && companyId.Value != Guid.Empty)
            query = query.Where(e => e.CompanyId == companyId.Value);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
            query = query.Where(e => e.BranchId == branchId.Value);

        if (customerId.HasValue && customerId.Value != Guid.Empty)
            query = query.Where(e => e.CustomerId == customerId.Value);

        if (!string.IsNullOrWhiteSpace(financialYear))
            query = query.Where(e => e.FinancialYear == financialYear.Trim());

        if (fromDate.HasValue)
            query = query.Where(e => e.EstimateDate >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(e => e.EstimateDate <= toDate.Value.Date.AddDays(1).AddTicks(-1));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e =>
                e.EstimateNumber.ToLower().Contains(term) ||
                e.CustomerName.ToLower().Contains(term) ||
                (e.CustomerGstin != null && e.CustomerGstin.ToLower().Contains(term)) ||
                (e.ReferenceNumber != null && e.ReferenceNumber.ToLower().Contains(term)));
        }

        var allFiltered = await query.ToListAsync(cancellationToken);

        // Evaluate expiry dynamically for summary counts and status filter
        if (status.HasValue)
        {
            allFiltered = allFiltered.Where(e => ComputeEffectiveStatus(e) == status.Value).ToList();
        }

        var summary = new EstimateSummaryDto
        {
            TotalEstimates = allFiltered.Count,
            DraftCount = allFiltered.Count(e => ComputeEffectiveStatus(e) == EstimateStatus.Draft),
            SentCount = allFiltered.Count(e => ComputeEffectiveStatus(e) == EstimateStatus.Sent),
            AcceptedCount = allFiltered.Count(e => ComputeEffectiveStatus(e) == EstimateStatus.Accepted),
            RejectedCount = allFiltered.Count(e => ComputeEffectiveStatus(e) == EstimateStatus.Rejected),
            ExpiredCount = allFiltered.Count(e => ComputeEffectiveStatus(e) == EstimateStatus.Expired),
            ConvertedCount = allFiltered.Count(e => ComputeEffectiveStatus(e) == EstimateStatus.Converted),
            TotalEstimateValue = allFiltered.Sum(e => e.GrandTotal),
            ConvertedEstimateValue = allFiltered.Where(e => e.Status == EstimateStatus.Converted).Sum(e => e.GrandTotal)
        };

        bool asc = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);
        IEnumerable<Estimate> sorted = (sortBy?.ToLowerInvariant()) switch
        {
            "number" or "estimatenumber" => asc ? allFiltered.OrderBy(e => e.EstimateNumber) : allFiltered.OrderByDescending(e => e.EstimateNumber),
            "value" or "grandtotal" => asc ? allFiltered.OrderBy(e => e.GrandTotal) : allFiltered.OrderByDescending(e => e.GrandTotal),
            "validuntil" => asc ? allFiltered.OrderBy(e => e.ValidUntil) : allFiltered.OrderByDescending(e => e.ValidUntil),
            "customer" or "customername" => asc ? allFiltered.OrderBy(e => e.CustomerName) : allFiltered.OrderByDescending(e => e.CustomerName),
            _ => asc ? allFiltered.OrderBy(e => e.EstimateDate).ThenBy(e => e.CreatedAt) : allFiltered.OrderByDescending(e => e.EstimateDate).ThenByDescending(e => e.CreatedAt)
        };

        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 100);
        var pagedIds = sorted.Skip((safePage - 1) * safeSize).Take(safeSize).Select(e => e.Id).ToList();

        var detailed = await _context.Estimates
            .AsNoTracking()
            .Include(e => e.Company)
            .Include(e => e.Branch)
            .Include(e => e.Items)
            .Include(e => e.StatusHistories.OrderByDescending(h => h.ChangedAt))
            .Where(e => pagedIds.Contains(e.Id))
            .ToListAsync(cancellationToken);

        var orderedItems = pagedIds
            .Select(id => detailed.First(d => d.Id == id))
            .Select(MapToDto)
            .ToList();

        return new EstimatePagedResponseDto
        {
            Items = orderedItems,
            TotalCount = allFiltered.Count,
            Page = safePage,
            PageSize = safeSize,
            Summary = summary
        };
    }

    public async Task<EstimateDto> GetEstimateByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var estimate = await _context.Estimates
            .AsNoTracking()
            .Include(e => e.Company)
            .Include(e => e.Branch)
            .Include(e => e.Items)
            .Include(e => e.StatusHistories.OrderByDescending(h => h.ChangedAt))
            .FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Estimate {id} not found.");

        await _authService.EnsureBranchAccessAsync(userId, estimate.BranchId, cancellationToken);
        return MapToDto(estimate);
    }

    public async Task<EstimateDto> CreateEstimateAsync(
        CreateOrUpdateEstimateRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        await _authService.EnsureBranchAccessAsync(userId, request.BranchId, cancellationToken);

        if (request.Items == null || request.Items.Count == 0)
            throw new ArgumentException("Estimate must contain at least one item.");

        var branch = await _context.Branches
            .Include(b => b.Company)
            .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Branch {request.BranchId} not found.");

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        var userName = user?.FullName ?? user?.Username ?? "Staff";

        Customer? customer = null;
        if (request.CustomerId.HasValue && request.CustomerId.Value != Guid.Empty)
        {
            customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value && c.TenantId == tenantId, cancellationToken)
                ?? throw new KeyNotFoundException($"Customer {request.CustomerId.Value} not found.");

            if (customer.CompanyId.HasValue && customer.CompanyId.Value != branch.CompanyId)
                throw new UnauthorizedAccessException("Customer belongs to a different company.");
        }

        var (calc, lineSnapshots) = await PrepareAndCalculateItemsAsync(tenantId, branch, customer, request, userId, cancellationToken);

        var estimateDate = request.EstimateDate ?? DateTime.UtcNow;
        var validUntil = request.ValidUntil ?? estimateDate.AddDays(15);
        var financialYear = ResolveFinancialYear(estimateDate);
        var (estimateNumber, _) = await GenerateNextEstimateNumberAsync(tenantId, branch, financialYear, cancellationToken);

        var estimate = new Estimate
        {
            TenantId = tenantId,
            CompanyId = branch.CompanyId,
            BranchId = branch.Id,
            CustomerId = customer?.Id,
            PreparedByUserId = userId,
            PreparedByUserName = userName,
            EstimateNumber = estimateNumber,
            FinancialYear = financialYear,
            EstimateDate = estimateDate,
            ValidUntil = validUntil,
            Status = EstimateStatus.Draft,
            ReferenceNumber = request.ReferenceNumber?.Trim(),
            TermsAndConditions = string.IsNullOrWhiteSpace(request.TermsAndConditions)
                ? "Prices valid until validity date. Subject to stock availability upon order confirmation."
                : request.TermsAndConditions.Trim(),
            CustomerNotes = request.CustomerNotes?.Trim(),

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
            CustomerBillingAddress = !string.IsNullOrWhiteSpace(request.CustomerBillingAddress)
                ? request.CustomerBillingAddress.Trim()
                : (customer?.Address ?? customer?.RegisteredAddress),
            CustomerDeliveryAddress = !string.IsNullOrWhiteSpace(request.CustomerDeliveryAddress)
                ? request.CustomerDeliveryAddress.Trim()
                : (!string.IsNullOrWhiteSpace(customer?.DeliveryAddress)
                    ? customer.DeliveryAddress
                    : (!string.IsNullOrWhiteSpace(request.CustomerBillingAddress)
                        ? request.CustomerBillingAddress.Trim()
                        : (customer?.Address ?? customer?.RegisteredAddress))),
            CustomerState = customer?.State ?? request.CustomerState?.Trim() ?? branch.State,
            CustomerStateCode = customer?.StateCode,
            CustomerVerificationStatusSnapshot = customer != null
                ? GstinVerificationService.FormatVerificationStatusLabel(customer.VerificationStatus)
                : null
        };

        ApplyCalculationToEstimate(estimate, request, calc, lineSnapshots, branch);

        estimate.StatusHistories.Add(new EstimateStatusHistory
        {
            TenantId = tenantId,
            FromStatus = null,
            ToStatus = EstimateStatus.Draft,
            ChangedAt = DateTime.UtcNow,
            ChangedByUserId = userId,
            ChangedByUserName = userName,
            ReasonOrNotes = "Estimate created as Draft"
        });

        await _context.Estimates.AddAsync(estimate, cancellationToken);
        await _context.AuditLogs.AddAsync(new AuditLog
        {
            TenantId = tenantId,
            UserId = userId,
            UserName = userName,
            Action = "CREATE_ESTIMATE",
            EntityName = "Estimate",
            EntityId = estimate.Id.ToString(),
            NewValuesJson = JsonSerializer.Serialize(new { estimate.EstimateNumber, estimate.CompanyId, estimate.BranchId, estimate.GrandTotal })
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return await GetEstimateByIdAsync(estimate.Id, userId, cancellationToken);
    }

    public async Task<EstimateDto> UpdateDraftEstimateAsync(
        Guid id,
        CreateOrUpdateEstimateRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var estimate = await _context.Estimates
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Estimate {id} not found.");

        await _authService.EnsureBranchAccessAsync(userId, estimate.BranchId, cancellationToken);

        if (estimate.Status != EstimateStatus.Draft)
            throw new InvalidOperationException($"Only Draft estimates can be edited. Current status is {estimate.Status}.");

        if (request.BranchId != Guid.Empty && request.BranchId != estimate.BranchId)
            throw new InvalidOperationException("Cannot move an existing estimate to a different branch.");

        var branch = await _context.Branches
            .Include(b => b.Company)
            .FirstOrDefaultAsync(b => b.Id == estimate.BranchId, cancellationToken)
            ?? throw new KeyNotFoundException("Branch not found.");

        Customer? customer = null;
        if (request.CustomerId.HasValue && request.CustomerId.Value != Guid.Empty)
        {
            customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value && c.TenantId == tenantId, cancellationToken)
                ?? throw new KeyNotFoundException("Customer not found.");

            if (customer.CompanyId.HasValue && customer.CompanyId.Value != branch.CompanyId)
                throw new UnauthorizedAccessException("Customer belongs to a different company.");
        }

        var (calc, lineSnapshots) = await PrepareAndCalculateItemsAsync(tenantId, branch, customer, request, userId, cancellationToken);

        estimate.CustomerId = customer?.Id;
        if (request.EstimateDate.HasValue) estimate.EstimateDate = request.EstimateDate.Value;
        if (request.ValidUntil.HasValue) estimate.ValidUntil = request.ValidUntil.Value;
        estimate.ReferenceNumber = request.ReferenceNumber?.Trim();
        estimate.TermsAndConditions = request.TermsAndConditions?.Trim() ?? estimate.TermsAndConditions;
        estimate.CustomerNotes = request.CustomerNotes?.Trim();
        estimate.CustomerName = customer?.Name ?? (string.IsNullOrWhiteSpace(request.CustomerName) ? "Walk-in Customer" : request.CustomerName.Trim());
        estimate.CustomerLegalName = customer?.LegalName ?? request.CustomerLegalName?.Trim();
        estimate.CustomerTradeName = customer?.TradeName ?? request.CustomerTradeName?.Trim();
        estimate.CustomerPhone = customer?.Phone ?? request.CustomerPhone?.Trim();
        estimate.CustomerGstin = customer?.GSTIN ?? request.CustomerGstin?.Trim()?.ToUpper();
        var updatedEstBilling = !string.IsNullOrWhiteSpace(request.CustomerBillingAddress)
            ? request.CustomerBillingAddress.Trim()
            : (customer?.Address ?? customer?.RegisteredAddress);
        estimate.CustomerBillingAddress = updatedEstBilling;
        estimate.CustomerDeliveryAddress = !string.IsNullOrWhiteSpace(request.CustomerDeliveryAddress)
            ? request.CustomerDeliveryAddress.Trim()
            : (!string.IsNullOrWhiteSpace(customer?.DeliveryAddress) ? customer.DeliveryAddress : updatedEstBilling);
        estimate.CustomerState = customer?.State ?? request.CustomerState?.Trim() ?? branch.State;
        estimate.CustomerStateCode = customer?.StateCode;
        estimate.CustomerVerificationStatusSnapshot = customer != null
            ? GstinVerificationService.FormatVerificationStatusLabel(customer.VerificationStatus)
            : null;

        _context.EstimateItems.RemoveRange(estimate.Items.ToList());
        estimate.Items.Clear();

        ApplyCalculationToEstimate(estimate, request, calc, lineSnapshots, branch);
        foreach (var addedItem in estimate.Items)
        {
            addedItem.EstimateId = estimate.Id;
            _context.Entry(addedItem).State = EntityState.Added;
        }
        estimate.Version += 1;

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        await _context.AuditLogs.AddAsync(new AuditLog
        {
            TenantId = tenantId,
            UserId = userId,
            UserName = user?.Username,
            Action = "UPDATE_ESTIMATE",
            EntityName = "Estimate",
            EntityId = estimate.Id.ToString(),
            NewValuesJson = JsonSerializer.Serialize(new { estimate.EstimateNumber, estimate.GrandTotal, itemCount = estimate.Items.Count })
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetEstimateByIdAsync(estimate.Id, userId, cancellationToken);
    }

    public async Task DeleteEstimateAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var estimate = await _context.Estimates
            .FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Estimate {id} not found.");

        await _authService.EnsureBranchAccessAsync(userId, estimate.BranchId, cancellationToken);

        if (_featureAccessService != null)
        {
            await _featureAccessService.EnsureEnabledAsync(tenantId, estimate.BranchId, "estimate.delete", cancellationToken);
        }

        if (estimate.Status == EstimateStatus.Converted || estimate.ConvertedSaleId.HasValue)
        {
            throw new InvalidOperationException("Converted estimates cannot be deleted because an invoice has already been generated.");
        }

        // Soft-delete hides this estimate from all lists, searches, details, reports, and exports.
        // Estimates never deduct stock, so no inventory reversal is needed.
        estimate.IsDeleted = true;
        estimate.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<EstimateDto> MarkSentAsync(Guid id, string? notes, Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var estimate = await _context.Estimates
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Estimate {id} not found.");

        await _authService.EnsureBranchAccessAsync(userId, estimate.BranchId, cancellationToken);

        if (estimate.Status != EstimateStatus.Draft && estimate.Status != EstimateStatus.Sent)
            throw new InvalidOperationException($"Cannot mark estimate as Sent from status {estimate.Status}.");

        var prevStatus = estimate.Status;
        var sentSnapshot = JsonSerializer.Serialize(new
        {
            estimate.EstimateNumber,
            estimate.EstimateDate,
            estimate.ValidUntil,
            estimate.CustomerName,
            estimate.CustomerGstin,
            estimate.GrandTotal,
            Items = estimate.Items.Select(i => new { i.SKU, i.ProductName, i.Quantity, i.UnitPrice, i.LineTotal })
        });

        estimate.Status = EstimateStatus.Sent;
        estimate.SentAt = DateTime.UtcNow;
        estimate.SentSnapshotJson = sentSnapshot;

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        await _context.EstimateStatusHistories.AddAsync(new EstimateStatusHistory
        {
            TenantId = tenantId,
            EstimateId = estimate.Id,
            FromStatus = prevStatus,
            ToStatus = EstimateStatus.Sent,
            ChangedAt = DateTime.UtcNow,
            ChangedByUserId = userId,
            ChangedByUserName = user?.FullName ?? user?.Username,
            ReasonOrNotes = string.IsNullOrWhiteSpace(notes) ? "Marked as Sent to customer" : notes.Trim(),
            SnapshotJson = sentSnapshot
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetEstimateByIdAsync(estimate.Id, userId, cancellationToken);
    }

    public async Task<EstimateDto> AcceptEstimateAsync(Guid id, string? notes, Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var estimate = await _context.Estimates
            .FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Estimate {id} not found.");

        await _authService.EnsureBranchAccessAsync(userId, estimate.BranchId, cancellationToken);
        await _authService.EnsurePermissionAsync(userId, "pos.discount", cancellationToken);

        if (estimate.Status is EstimateStatus.Converted or EstimateStatus.Rejected or EstimateStatus.Expired)
            throw new InvalidOperationException($"Cannot accept estimate in status {estimate.Status}.");

        var prevStatus = estimate.Status;
        estimate.Status = EstimateStatus.Accepted;
        estimate.AcceptedAt = DateTime.UtcNow;
        estimate.AcceptedByUserId = userId;

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        await _context.EstimateStatusHistories.AddAsync(new EstimateStatusHistory
        {
            TenantId = tenantId,
            EstimateId = estimate.Id,
            FromStatus = prevStatus,
            ToStatus = EstimateStatus.Accepted,
            ChangedAt = DateTime.UtcNow,
            ChangedByUserId = userId,
            ChangedByUserName = user?.FullName ?? user?.Username,
            ReasonOrNotes = string.IsNullOrWhiteSpace(notes) ? "Customer accepted estimate" : notes.Trim()
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetEstimateByIdAsync(estimate.Id, userId, cancellationToken);
    }

    public async Task<EstimateDto> RejectEstimateAsync(Guid id, string? reason, Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var estimate = await _context.Estimates
            .FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Estimate {id} not found.");

        await _authService.EnsureBranchAccessAsync(userId, estimate.BranchId, cancellationToken);
        await _authService.EnsurePermissionAsync(userId, "pos.discount", cancellationToken);

        if (estimate.Status == EstimateStatus.Converted)
            throw new InvalidOperationException("Converted estimates cannot be rejected.");

        var prevStatus = estimate.Status;
        estimate.Status = EstimateStatus.Rejected;
        estimate.RejectedAt = DateTime.UtcNow;
        estimate.RejectedByUserId = userId;
        estimate.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Customer declined quotation" : reason.Trim();

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        await _context.EstimateStatusHistories.AddAsync(new EstimateStatusHistory
        {
            TenantId = tenantId,
            EstimateId = estimate.Id,
            FromStatus = prevStatus,
            ToStatus = EstimateStatus.Rejected,
            ChangedAt = DateTime.UtcNow,
            ChangedByUserId = userId,
            ChangedByUserName = user?.FullName ?? user?.Username,
            ReasonOrNotes = estimate.RejectionReason
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetEstimateByIdAsync(estimate.Id, userId, cancellationToken);
    }

    public async Task<EstimateDto> ExpireEstimateAsync(Guid id, string? notes, Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var estimate = await _context.Estimates
            .FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Estimate {id} not found.");

        await _authService.EnsureBranchAccessAsync(userId, estimate.BranchId, cancellationToken);

        if (estimate.Status is EstimateStatus.Converted or EstimateStatus.Rejected)
            throw new InvalidOperationException($"Cannot expire estimate in status {estimate.Status}.");

        var prevStatus = estimate.Status;
        estimate.Status = EstimateStatus.Expired;
        estimate.ExpiredAt = DateTime.UtcNow;

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        await _context.EstimateStatusHistories.AddAsync(new EstimateStatusHistory
        {
            TenantId = tenantId,
            EstimateId = estimate.Id,
            FromStatus = prevStatus,
            ToStatus = EstimateStatus.Expired,
            ChangedAt = DateTime.UtcNow,
            ChangedByUserId = userId,
            ChangedByUserName = user?.FullName ?? user?.Username,
            ReasonOrNotes = string.IsNullOrWhiteSpace(notes) ? "Marked as Expired" : notes.Trim()
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetEstimateByIdAsync(estimate.Id, userId, cancellationToken);
    }

    public async Task<EstimateConversionPreviewDto> GetConversionPreviewAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var estimate = await _context.Estimates
            .AsNoTracking()
            .Include(e => e.Branch)
                .ThenInclude(b => b!.Company)
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Estimate {id} not found.");

        await _authService.EnsureBranchAccessAsync(userId, estimate.BranchId, cancellationToken);

        var warnings = new List<string>();
        bool isExpired = estimate.ValidUntil.Date < DateTime.UtcNow.Date || estimate.Status == EstimateStatus.Expired;
        if (isExpired)
            warnings.Add($"Estimate expired on {estimate.ValidUntil:dd MMM yyyy}. Operator confirmation is required.");

        if (estimate.Status == EstimateStatus.Converted)
            warnings.Add($"Already converted to Invoice {estimate.ConvertedInvoiceNumber}.");
        else if (estimate.Status != EstimateStatus.Accepted)
            warnings.Add($"Estimate must be Accepted before conversion (current status: {estimate.Status}).");

        var variantIds = estimate.Items.Select(i => i.ProductVariantId).Distinct().ToList();
        var variants = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.TaxRate)
            .Where(v => variantIds.Contains(v.Id) && v.TenantId == tenantId)
            .ToDictionaryAsync(v => v.Id, cancellationToken);

        var stocks = await _context.BranchStocks
            .AsNoTracking()
            .Where(bs => bs.BranchId == estimate.BranchId && variantIds.Contains(bs.ProductVariantId))
            .ToDictionaryAsync(bs => bs.ProductVariantId, cancellationToken);

        bool hasPriceChanges = false;
        bool hasTaxChanges = false;
        bool hasInsufficientStock = false;
        var checks = new List<EstimateConversionLineCheckDto>();
        var currentLineInputs = new List<BillingLineInput>();

        foreach (var item in estimate.Items)
        {
            variants.TryGetValue(item.ProductVariantId, out var variant);
            stocks.TryGetValue(item.ProductVariantId, out var bs);
            var availableStock = bs != null ? bs.CurrentStock - bs.AllocatedStock : 0m;
            var stockOk = variant != null && variant.IsActive && !variant.IsDeleted && availableStock >= item.Quantity;
            if (!stockOk) hasInsufficientStock = true;

            var currentPrice = variant?.SellingPrice ?? item.UnitPrice;
            var currentTaxRate = variant?.TaxRate?.RatePercentage ?? item.TaxRatePercentage;

            var priceChanged = Math.Abs(currentPrice - item.UnitPrice) >= 0.01m;
            var taxChanged = Math.Abs(currentTaxRate - item.TaxRatePercentage) >= 0.01m;
            if (priceChanged) hasPriceChanges = true;
            if (taxChanged) hasTaxChanges = true;

            checks.Add(new EstimateConversionLineCheckDto
            {
                ProductVariantId = item.ProductVariantId,
                ProductName = item.ProductName,
                VariantName = item.VariantName,
                SKU = item.SKU,
                RequestedQuantity = item.Quantity,
                AvailableBranchStock = availableStock,
                IsStockSufficient = stockOk,
                EstimateUnitPrice = item.UnitPrice,
                CurrentUnitPrice = currentPrice,
                HasPriceChanged = priceChanged,
                EstimateTaxRate = item.TaxRatePercentage,
                CurrentTaxRate = currentTaxRate,
                HasTaxChanged = taxChanged
            });

            if (variant != null)
            {
                currentLineInputs.Add(new BillingLineInput
                {
                    Variant = variant,
                    Quantity = item.Quantity,
                    UnitPrice = currentPrice,
                    DiscountPercentage = item.DiscountPercentage,
                    DiscountAmount = item.DiscountAmount
                });
            }
        }

        if (hasPriceChanges)
            warnings.Add("Current catalog selling prices differ from the rates quoted on this estimate.");
        if (hasTaxChanges)
            warnings.Add("Current GST tax rates differ from those active when this estimate was created.");
        if (hasInsufficientStock)
            warnings.Add("One or more items have insufficient branch stock for immediate invoicing.");

        decimal projectedTotal = estimate.GrandTotal;
        if (currentLineInputs.Count == estimate.Items.Count && currentLineInputs.Count > 0)
        {
            var taxSetting = await _context.TenantTaxSettings.AsNoTracking()
                .FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);
            var taxInclusive = taxSetting?.IsTaxInclusivePricing ?? estimate.IsTaxInclusivePricing;
            var currentCalc = BillingCalculationEngine.Calculate(
                currentLineInputs,
                estimate.TaxMode,
                taxInclusive,
                estimate.IsInterState,
                estimate.OverallDiscountPercentage,
                estimate.OverallDiscountAmount);
            projectedTotal = currentCalc.GrandTotal;
        }

        return new EstimateConversionPreviewDto
        {
            EstimateId = estimate.Id,
            EstimateNumber = estimate.EstimateNumber,
            CanConvert = estimate.Status == EstimateStatus.Accepted && estimate.ConvertedSaleId == null && !hasInsufficientStock,
            IsExpired = isExpired,
            HasPriceChanges = hasPriceChanges,
            HasTaxChanges = hasTaxChanges,
            HasInsufficientStock = hasInsufficientStock,
            Warnings = warnings,
            EstimateGrandTotal = estimate.GrandTotal,
            CurrentPricesGrandTotal = projectedTotal,
            LineChecks = checks
        };
    }

    public async Task<EstimateDto> ConvertToInvoiceAsync(
        Guid id,
        ConvertEstimateToInvoiceRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = RequireTenantId();
        var estimate = await _context.Estimates
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Estimate {id} not found.");

        await _authService.EnsureBranchAccessAsync(userId, estimate.BranchId, cancellationToken);
        await _authService.EnsurePermissionAsync(userId, "pos.discount", cancellationToken);

        // Guard against duplicate conversion
        if (estimate.Status == EstimateStatus.Converted || estimate.ConvertedSaleId.HasValue)
            throw new InvalidOperationException($"Estimate {estimate.EstimateNumber} has already been converted to invoice {estimate.ConvertedInvoiceNumber}. Duplicate conversion is blocked.");

        if (estimate.Status != EstimateStatus.Accepted)
            throw new InvalidOperationException($"Only Accepted estimates can be converted to an invoice. Current status: {estimate.Status}.");

        var preview = await GetConversionPreviewAsync(id, userId, cancellationToken);
        if ((preview.IsExpired || preview.HasPriceChanges || preview.HasTaxChanges) && !request.ConfirmWithWarnings)
        {
            throw new InvalidOperationException("Estimate has expiration, price, or tax change warnings. Operator confirmation is required before invoicing.");
        }

        // Verify current catalog items are active before handing off to SaleService
        var variantMap = await _context.ProductVariants
            .AsNoTracking()
            .Where(v => estimate.Items.Select(i => i.ProductVariantId).Contains(v.Id) && v.TenantId == tenantId)
            .ToDictionaryAsync(v => v.Id, cancellationToken);

        var checkoutRequest = new CheckoutSaleRequest
        {
            BranchId = estimate.BranchId,
            CustomerId = estimate.CustomerId,
            DocumentType = estimate.TaxMode,
            CustomerName = estimate.CustomerName,
            CustomerLegalName = estimate.CustomerLegalName,
            CustomerTradeName = estimate.CustomerTradeName,
            CustomerPhone = estimate.CustomerPhone,
            CustomerGstin = estimate.CustomerGstin,
            CustomerAddress = estimate.CustomerBillingAddress,
            CustomerBillingAddress = estimate.CustomerBillingAddress,
            CustomerDeliveryAddress = estimate.CustomerDeliveryAddress,
            CustomerVerificationStatusSnapshot = estimate.CustomerVerificationStatusSnapshot,
            BillDiscountPercentage = estimate.OverallDiscountPercentage,
            BillDiscountAmount = estimate.OverallDiscountAmount,
            PrimaryPaymentMethod = request.PrimaryPaymentMethod,
            PaidAmount = request.PaidAmount,
            Payments = request.Payments,
            DueDate = request.DueDate,
            Notes = string.IsNullOrWhiteSpace(request.Notes)
                ? $"Converted from Estimate {estimate.EstimateNumber}"
                : request.Notes.Trim(),
            Items = estimate.Items.Select(item =>
            {
                variantMap.TryGetValue(item.ProductVariantId, out var variant);
                var unitPrice = request.UseCurrentCatalogPrices && variant != null
                    ? variant.SellingPrice
                    : item.UnitPrice;

                return new CheckoutSaleItemRequest
                {
                    ProductVariantId = item.ProductVariantId,
                    Quantity = item.Quantity,
                    UnitPrice = unitPrice,
                    DiscountPercentage = item.DiscountPercentage,
                    DiscountAmount = item.DiscountAmount
                };
            }).ToList()
        };

        // Re-check atomic version right before invoking normal sales workflow
        var expectedVersion = estimate.Version;
        var createdSale = await _saleService.CheckoutSaleAsync(checkoutRequest, userId, cancellationToken);

        // Reload tracked estimate and ensure no concurrent conversion happened
        var tracked = await _context.Estimates
            .FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException("Estimate not found.");

        if (tracked.Status == EstimateStatus.Converted || tracked.ConvertedSaleId.HasValue || tracked.Version != expectedVersion)
        {
            throw new InvalidOperationException("Concurrent duplicate conversion detected.");
        }

        tracked.Status = EstimateStatus.Converted;
        tracked.ConvertedAt = DateTime.UtcNow;
        tracked.ConvertedByUserId = userId;
        tracked.ConvertedSaleId = createdSale.Id;
        tracked.ConvertedInvoiceNumber = createdSale.InvoiceNumber;
        tracked.Version += 1;

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        await _context.EstimateStatusHistories.AddAsync(new EstimateStatusHistory
        {
            TenantId = tenantId,
            EstimateId = tracked.Id,
            FromStatus = EstimateStatus.Accepted,
            ToStatus = EstimateStatus.Converted,
            ChangedAt = DateTime.UtcNow,
            ChangedByUserId = userId,
            ChangedByUserName = user?.FullName ?? user?.Username,
            ReasonOrNotes = $"Converted to Invoice {createdSale.InvoiceNumber}"
        }, cancellationToken);

        await _context.AuditLogs.AddAsync(new AuditLog
        {
            TenantId = tenantId,
            UserId = userId,
            UserName = user?.Username,
            Action = "CONVERT_ESTIMATE",
            EntityName = "Estimate",
            EntityId = tracked.Id.ToString(),
            NewValuesJson = JsonSerializer.Serialize(new
            {
                tracked.EstimateNumber,
                createdSale.InvoiceNumber,
                createdSale.Id,
                createdSale.GrandTotal
            })
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        return await GetEstimateByIdAsync(tracked.Id, userId, cancellationToken);
    }

    public async Task<EstimateReportsDto> GetEstimateReportsAsync(
        Guid? companyId,
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        int expiringWithinDays,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var listResult = await GetEstimatesAsync(
            companyId, branchId, null, null, null, null, fromDate, toDate,
            page: 1, pageSize: 100, sortBy: "date", sortDir: "desc", userId, cancellationToken);

        var rows = listResult.Items;

        var byCustomer = rows
            .GroupBy(e => new { e.CustomerId, e.CustomerName, e.CustomerGstin })
            .Select(g => new EstimateCustomerReportRowDto
            {
                CustomerId = g.Key.CustomerId,
                CustomerName = g.Key.CustomerName,
                CustomerGstin = g.Key.CustomerGstin,
                EstimateCount = g.Count(),
                AcceptedCount = g.Count(x => x.Status == EstimateStatus.Accepted),
                ConvertedCount = g.Count(x => x.Status == EstimateStatus.Converted),
                TotalValue = g.Sum(x => x.GrandTotal),
                ConvertedValue = g.Where(x => x.Status == EstimateStatus.Converted).Sum(x => x.GrandTotal)
            })
            .OrderByDescending(x => x.TotalValue)
            .ToList();

        var byBranch = rows
            .GroupBy(e => new { e.BranchId, e.BranchCode, e.BranchName, e.CompanyTradeName })
            .Select(g => new EstimateBranchReportRowDto
            {
                BranchId = g.Key.BranchId,
                BranchCode = g.Key.BranchCode ?? string.Empty,
                BranchName = g.Key.BranchName,
                CompanyName = g.Key.CompanyTradeName ?? string.Empty,
                EstimateCount = g.Count(),
                ConvertedCount = g.Count(x => x.Status == EstimateStatus.Converted),
                TotalValue = g.Sum(x => x.GrandTotal),
                ConvertedValue = g.Where(x => x.Status == EstimateStatus.Converted).Sum(x => x.GrandTotal)
            })
            .OrderByDescending(x => x.TotalValue)
            .ToList();

        var byStatus = Enum.GetValues<EstimateStatus>()
            .Select(st => new EstimateStatusReportRowDto
            {
                Status = st,
                StatusName = st.ToString(),
                Count = rows.Count(r => r.Status == st),
                TotalValue = rows.Where(r => r.Status == st).Sum(r => r.GrandTotal)
            })
            .ToList();

        var convertedRows = rows.Where(r => r.Status == EstimateStatus.Converted && r.ConvertedSaleId.HasValue).ToList();
        var saleIds = convertedRows.Select(r => r.ConvertedSaleId!.Value).Distinct().ToList();
        var saleTotals = await _context.Sales.AsNoTracking()
            .Where(s => saleIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.GrandTotal, cancellationToken);

        var conversions = convertedRows.Select(r => new EstimateConversionReportRowDto
        {
            EstimateId = r.Id,
            EstimateNumber = r.EstimateNumber,
            EstimateDate = r.EstimateDate,
            CustomerName = r.CustomerName,
            BranchName = r.BranchName,
            EstimateTotal = r.GrandTotal,
            ConvertedInvoiceNumber = r.ConvertedInvoiceNumber,
            ConvertedAt = r.ConvertedAt,
            InvoiceGrandTotal = r.ConvertedSaleId.HasValue && saleTotals.TryGetValue(r.ConvertedSaleId.Value, out var invTot)
                ? invTot
                : r.GrandTotal
        }).ToList();

        var pending = rows
            .Where(r => r.Status is EstimateStatus.Draft or EstimateStatus.Sent or EstimateStatus.Accepted)
            .OrderBy(r => r.ValidUntil)
            .ToList();

        var cutoff = DateTime.UtcNow.Date.AddDays(Math.Max(0, expiringWithinDays));
        var expiring = rows
            .Where(r => (r.Status is EstimateStatus.Draft or EstimateStatus.Sent or EstimateStatus.Accepted or EstimateStatus.Expired)
                        && r.ValidUntil.Date <= cutoff)
            .OrderBy(r => r.ValidUntil)
            .ToList();

        return new EstimateReportsDto
        {
            Summary = listResult.Summary,
            Register = rows,
            ByCustomer = byCustomer,
            ByBranch = byBranch,
            ByStatus = byStatus,
            ConversionReport = conversions,
            PendingFollowUp = pending,
            ExpiringEstimates = expiring
        };
    }

    public async Task<byte[]> ExportEstimatesReportAsync(
        Guid? companyId,
        Guid? branchId,
        DateTime? fromDate,
        DateTime? toDate,
        string format,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var report = await GetEstimateReportsAsync(companyId, branchId, fromDate, toDate, 7, userId, cancellationToken);
        var rows = new List<string[]>
        {
            new[] { "Estimate Number", "Estimate Date", "Valid Until", "Company", "Branch", "Customer", "Customer GSTIN", "Status", "Taxable Value", "Total Tax", "Grand Total", "Converted Invoice" }
        };

        foreach (var e in report.Register)
        {
            rows.Add(new[]
            {
                e.EstimateNumber,
                e.EstimateDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                e.ValidUntil.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                e.CompanyTradeName ?? e.CompanyLegalName ?? string.Empty,
                e.BranchCode ?? e.BranchName,
                e.CustomerName,
                e.CustomerGstin ?? string.Empty,
                e.StatusName,
                e.TaxableAmount.ToString("0.00", CultureInfo.InvariantCulture),
                e.TotalTaxAmount.ToString("0.00", CultureInfo.InvariantCulture),
                e.GrandTotal.ToString("0.00", CultureInfo.InvariantCulture),
                e.ConvertedInvoiceNumber ?? string.Empty
            });
        }

        if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
            return OpenXmlSpreadsheetBuilder.BuildCsv(rows);

        return OpenXmlSpreadsheetBuilder.BuildXlsx("Estimate_Register", rows, new HashSet<int> { 8, 9, 10 });
    }

    private async Task<(BillingCalculationSummary Calc, List<decimal> CatalogPrices)> PrepareAndCalculateItemsAsync(
        Guid tenantId,
        Branch branch,
        Customer? customer,
        CreateOrUpdateEstimateRequest request,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (request.Items == null || request.Items.Count == 0)
            throw new ArgumentException("Estimate must contain at least one item.");

        var taxSetting = await _context.TenantTaxSettings.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);
        var isTaxInclusive = taxSetting?.IsTaxInclusivePricing ?? true;
        var isInterState = BillingCalculationEngine.ResolveIsInterState(
            customer?.State ?? request.CustomerState,
            customer?.GSTIN ?? request.CustomerGstin,
            branch.State,
            branch.StateCode,
            branch.Company?.StateCode);

        bool? canOverrideRate = null;
        var inputs = new List<BillingLineInput>(request.Items.Count);
        var catalogPrices = new List<decimal>(request.Items.Count);

        foreach (var itemReq in request.Items)
        {
            var variant = await _context.ProductVariants
                .AsNoTracking()
                .Include(v => v.Product)
                .Include(v => v.Unit)
                .Include(v => v.TaxRate)
                .FirstOrDefaultAsync(v => v.Id == itemReq.ProductVariantId && v.TenantId == tenantId, cancellationToken)
                ?? throw new KeyNotFoundException($"Product variant {itemReq.ProductVariantId} not found.");

            var effectivePrice = itemReq.UnitPrice > 0 ? itemReq.UnitPrice : variant.SellingPrice;
            if (Math.Abs(effectivePrice - variant.SellingPrice) >= 0.01m)
            {
                canOverrideRate ??= await _authService.HasPermissionAsync(userId, "pos.discount", cancellationToken);
                if (!canOverrideRate.Value)
                {
                    throw new UnauthorizedAccessException("Permission 'pos.discount' or Manager role is required to override unit rates.");
                }
            }

            inputs.Add(new BillingLineInput
            {
                Variant = variant,
                Quantity = itemReq.Quantity,
                UnitPrice = effectivePrice,
                DiscountPercentage = itemReq.DiscountPercentage,
                DiscountAmount = itemReq.DiscountAmount,
                Description = itemReq.Description
            });
            catalogPrices.Add(variant.SellingPrice);
        }

        var calc = BillingCalculationEngine.Calculate(
            inputs,
            request.TaxMode,
            isTaxInclusive,
            isInterState,
            request.OverallDiscountPercentage,
            request.OverallDiscountAmount,
            request.OtherCharges);

        return (calc, catalogPrices);
    }

    private static void ApplyCalculationToEstimate(
        Estimate estimate,
        CreateOrUpdateEstimateRequest request,
        BillingCalculationSummary calc,
        List<decimal> catalogPrices,
        Branch branch)
    {
        estimate.TaxMode = request.TaxMode;
        estimate.IsInterState = BillingCalculationEngine.ResolveIsInterState(
            estimate.CustomerState,
            estimate.CustomerGstin,
            branch.State,
            branch.StateCode,
            branch.Company?.StateCode);
        estimate.SubTotal = calc.SubTotal;
        estimate.ItemDiscountTotal = calc.ItemDiscountTotal;
        estimate.OverallDiscountPercentage = calc.BillDiscountPercentage;
        estimate.OverallDiscountAmount = calc.BillDiscountAmount;
        estimate.TotalDiscountAmount = calc.TotalDiscountAmount;
        estimate.TaxableAmount = calc.TaxableAmount;
        estimate.CgstAmount = calc.CgstAmount;
        estimate.SgstAmount = calc.SgstAmount;
        estimate.IgstAmount = calc.IgstAmount;
        estimate.TotalTaxAmount = calc.TotalTaxAmount;
        estimate.OtherCharges = calc.OtherCharges;
        estimate.OtherChargesDescription = request.OtherChargesDescription?.Trim();
        estimate.RoundOffAmount = calc.RoundOffAmount;
        estimate.GrandTotal = calc.GrandTotal;

        for (int i = 0; i < calc.Lines.Count; i++)
        {
            var line = calc.Lines[i];
            estimate.Items.Add(new EstimateItem
            {
                TenantId = estimate.TenantId,
                ProductVariantId = line.Variant.Id,
                ProductName = line.Variant.Product?.Name ?? string.Empty,
                VariantName = line.Variant.VariantName,
                SKU = line.Variant.SKU,
                HsnCode = line.Variant.Product?.HsnCode,
                Description = line.Description,
                UnitName = line.Variant.Unit?.Name ?? "Units",
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                CatalogUnitPriceSnapshot = catalogPrices[i],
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
        }
    }

    private static string ResolveFinancialYear(DateTime date)
    {
        var startYear = date.Month >= 4 ? date.Year : date.Year - 1;
        var endShort = (startYear + 1) % 100;
        return $"{startYear}-{endShort:D2}";
    }

    private async Task<(string EstimateNumber, int SequenceValue)> GenerateNextEstimateNumberAsync(
        Guid tenantId,
        Branch branch,
        string financialYear,
        CancellationToken cancellationToken)
    {
        var lockKey = $"{tenantId}:{branch.Id}:{financialYear}";
        var gate = SequenceLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);

        try
        {
            var formatSetting = await _context.TenantSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Group == "Billing" && s.Key == "EstimateNumberFormat", cancellationToken);

            var template = string.IsNullOrWhiteSpace(formatSetting?.Value)
                ? "EST-{BRANCH}-{FY_SHORT}-{SEQ}"
                : formatSetting.Value.Trim();

            var sequence = await _context.InvoiceSequences
                .FirstOrDefaultAsync(s => s.TenantId == tenantId &&
                                          s.BranchId == branch.Id &&
                                          s.DocumentType == DocumentType.EstimateQuotation &&
                                          s.FinancialYear == financialYear,
                                     cancellationToken);

            var branchCode = !string.IsNullOrWhiteSpace(branch.BranchCode)
                ? branch.BranchCode.Trim().ToUpperInvariant()
                : branch.Id.ToString("N")[..6].ToUpperInvariant();

            if (sequence == null)
            {
                sequence = new InvoiceSequence
                {
                    TenantId = tenantId,
                    CompanyId = branch.CompanyId,
                    BranchId = branch.Id,
                    DocumentType = DocumentType.EstimateQuotation,
                    Prefix = $"EST-{branchCode}",
                    FinancialYear = financialYear,
                    CurrentNumber = 1
                };
                await _context.InvoiceSequences.AddAsync(sequence, cancellationToken);
            }
            else
            {
                sequence.CurrentNumber += 1;
            }

            // Ensure uniqueness against existing EstimateNumber rows
            var shortFy = financialYear.Length == 7 && financialYear[4] == '-'
                ? $"{financialYear[2..4]}-{financialYear[5..7]}"
                : financialYear;

            string formatted;
            while (true)
            {
                formatted = template
                    .Replace("{PREFIX}", sequence.Prefix, StringComparison.OrdinalIgnoreCase)
                    .Replace("{BRANCH}", branchCode, StringComparison.OrdinalIgnoreCase)
                    .Replace("{FY}", financialYear, StringComparison.OrdinalIgnoreCase)
                    .Replace("{FY_SHORT}", shortFy, StringComparison.OrdinalIgnoreCase)
                    .Replace("{SEQ}", sequence.CurrentNumber.ToString("D4", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase);

                var exists = await _context.Estimates.AsNoTracking()
                    .AnyAsync(e => e.TenantId == tenantId && e.EstimateNumber == formatted, cancellationToken);
                if (!exists) break;
                sequence.CurrentNumber += 1;
            }

            await _context.SaveChangesAsync(cancellationToken);
            return (formatted, sequence.CurrentNumber);
        }
        finally
        {
            gate.Release();
        }
    }

    private static EstimateDto MapToDto(Estimate e)
    {
        var effectiveStatus = ComputeEffectiveStatus(e);
        var branch = e.Branch;
        var company = e.Company ?? branch?.Company;

        return new EstimateDto
        {
            Id = e.Id,
            CompanyId = e.CompanyId,
            BranchId = e.BranchId,
            BranchName = branch?.Name ?? string.Empty,
            BranchCode = branch?.BranchCode,
            BranchAddress = branch != null
                ? string.Join(", ", new[] { branch.AddressLine1, branch.AddressLine2 }.Where(x => !string.IsNullOrWhiteSpace(x)))
                : e.SellerAddress,
            BranchCity = branch?.City ?? e.SellerCity,
            BranchState = branch?.State ?? e.SellerState,
            BranchStateCode = branch?.StateCode ?? e.SellerStateCode,
            BranchPincode = branch?.Pincode,
            BranchPhone = branch?.Phone ?? e.SellerPhone,
            BranchEmail = branch?.Email ?? e.SellerEmail,
            CompanyLegalName = e.SellerLegalName ?? company?.LegalName,
            CompanyTradeName = e.SellerTradeName ?? company?.TradeName,
            CompanyGstin = e.SellerGstin ?? company?.GSTIN,
            CompanyAddress = company != null && !string.IsNullOrWhiteSpace(company.AddressLine1)
                ? string.Join(", ", new[] { company.AddressLine1, company.AddressLine2, company.City, company.State, company.Pincode }.Where(x => !string.IsNullOrWhiteSpace(x)))
                : (e.SellerAddress ?? string.Empty),

            EstimateNumber = e.EstimateNumber,
            FinancialYear = e.FinancialYear,
            EstimateDate = e.EstimateDate,
            ValidUntil = e.ValidUntil,
            Status = effectiveStatus,
            StatusName = effectiveStatus.ToString(),
            IsExpired = effectiveStatus == EstimateStatus.Expired || e.ValidUntil.Date < DateTime.UtcNow.Date,

            PreparedByUserId = e.PreparedByUserId,
            PreparedByUserName = e.PreparedByUserName,
            CustomerId = e.CustomerId,
            CustomerName = e.CustomerName,
            CustomerLegalName = e.CustomerLegalName,
            CustomerTradeName = e.CustomerTradeName,
            CustomerPhone = e.CustomerPhone,
            CustomerGstin = e.CustomerGstin,
            CustomerBillingAddress = e.CustomerBillingAddress,
            CustomerDeliveryAddress = e.CustomerDeliveryAddress,
            CustomerState = e.CustomerState,
            CustomerStateCode = e.CustomerStateCode,
            CustomerVerificationStatusSnapshot = e.CustomerVerificationStatusSnapshot,

            ReferenceNumber = e.ReferenceNumber,
            TermsAndConditions = e.TermsAndConditions,
            CustomerNotes = e.CustomerNotes,

            TaxMode = e.TaxMode,
            IsTaxInclusivePricing = e.IsTaxInclusivePricing,
            IsInterState = e.IsInterState,
            SubTotal = e.SubTotal,
            ItemDiscountTotal = e.ItemDiscountTotal,
            OverallDiscountPercentage = e.OverallDiscountPercentage,
            OverallDiscountAmount = e.OverallDiscountAmount,
            TotalDiscountAmount = e.TotalDiscountAmount,
            TaxableAmount = e.TaxableAmount,
            CgstAmount = e.CgstAmount,
            SgstAmount = e.SgstAmount,
            IgstAmount = e.IgstAmount,
            TotalTaxAmount = e.TotalTaxAmount,
            OtherCharges = e.OtherCharges,
            OtherChargesDescription = e.OtherChargesDescription,
            RoundOffAmount = e.RoundOffAmount,
            GrandTotal = e.GrandTotal,

            SentAt = e.SentAt,
            AcceptedAt = e.AcceptedAt,
            RejectedAt = e.RejectedAt,
            RejectionReason = e.RejectionReason,
            ExpiredAt = e.ExpiredAt,
            ConvertedAt = e.ConvertedAt,
            ConvertedSaleId = e.ConvertedSaleId,
            ConvertedInvoiceNumber = e.ConvertedInvoiceNumber,

            Items = e.Items.Select(i => new EstimateItemDto
            {
                Id = i.Id,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductName,
                VariantName = i.VariantName,
                SKU = i.SKU,
                HsnCode = i.HsnCode,
                Description = i.Description,
                UnitName = i.UnitName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                CatalogUnitPriceSnapshot = i.CatalogUnitPriceSnapshot,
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
            }).ToList(),
            StatusHistories = e.StatusHistories
                .OrderByDescending(h => h.ChangedAt)
                .Select(h => new EstimateStatusHistoryDto
                {
                    Id = h.Id,
                    FromStatus = h.FromStatus,
                    FromStatusName = h.FromStatus?.ToString(),
                    ToStatus = h.ToStatus,
                    ToStatusName = h.ToStatus.ToString(),
                    ChangedAt = h.ChangedAt,
                    ChangedByUserName = h.ChangedByUserName,
                    ReasonOrNotes = h.ReasonOrNotes
                }).ToList()
        };
    }
}
