using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Audit;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Core.Interfaces;
using AdityaPos.Core.Interfaces.Repositories;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public static class CustomerMapper
{
    public static CustomerDto MapToDto(Customer c)
    {
        var creditStatus = CustomerCreditStatus.GoodStanding;
        if (c.IsCreditBlocked)
            creditStatus = CustomerCreditStatus.Blocked;
        else if (c.CreditLimit > 0 && c.OutstandingBalance > c.CreditLimit)
            creditStatus = CustomerCreditStatus.OverLimit;
        else if (c.CreditLimit > 0 && c.OutstandingBalance >= c.CreditLimit * 0.9m)
            creditStatus = CustomerCreditStatus.NearLimit;

        return new CustomerDto
        {
            Id = c.Id,
            CompanyId = c.CompanyId,
            Code = c.Code,
            Name = c.Name,
            LegalName = c.LegalName,
            TradeName = c.TradeName,
            CustomerType = c.CustomerType,
            CustomerTypeName = FormatCustomerTypeName(c.CustomerType),
            ContactPerson = c.ContactPerson,
            Phone = c.Phone,
            Email = c.Email,
            GSTIN = c.GSTIN,
            RegisteredAddress = c.RegisteredAddress,
            Address = c.Address,
            BillingAddress = c.Address,
            DeliveryAddress = c.DeliveryAddress,
            District = c.District,
            City = c.City,
            State = c.State,
            StateCode = c.StateCode,
            Pincode = c.Pincode,
            CreditLimit = c.CreditLimit,
            OutstandingBalance = c.OutstandingBalance,
            CreditDays = c.CreditDays,
            IsCreditBlocked = c.IsCreditBlocked,
            CreditStatus = creditStatus,
            CreditStatusName = FormatCreditStatusName(creditStatus),
            IsWalkIn = c.IsWalkIn,
            IsActive = c.IsActive,
            GSTINStatus = c.GSTINStatus,
            TaxpayerType = c.TaxpayerType,
            RegistrationDate = c.RegistrationDate,
            CancellationDate = c.CancellationDate,
            LastVerifiedAt = c.LastVerifiedAt,
            LastVerificationResult = c.LastVerificationResult,
            LastVerificationSource = c.LastVerificationSource,
            VerificationStatus = c.VerificationStatus,
            VerificationStatusLabel = GstinVerificationService.FormatVerificationStatusLabel(c.VerificationStatus)
        };
    }

    public static string FormatCreditStatusName(CustomerCreditStatus status) => status switch
    {
        CustomerCreditStatus.GoodStanding => "Good Standing",
        CustomerCreditStatus.NearLimit => "Near Limit (90%+)",
        CustomerCreditStatus.OverLimit => "Credit Limit Exceeded",
        CustomerCreditStatus.Blocked => "Credit Blocked",
        _ => status.ToString()
    };

    public static string FormatCustomerTypeName(CustomerType type) => type switch
    {
        CustomerType.RegisteredB2B => "Registered B2B",
        CustomerType.CompositionDealer => "Composition Dealer",
        CustomerType.ContractorBuilder => "Contractor / Builder",
        CustomerType.GovernmentInstitutional => "Government / Institutional",
        _ => "Unregistered Retail"
    };
}

/// <summary>
/// Service implementation for Customer and Khata management operations.
/// </summary>
public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenantService _tenantService;
    private readonly AppDbContext? _context;
    private readonly ICompanyBranchAuthorizationService? _authService;
    private readonly ICurrentUserService? _currentUserService;

    public CustomerService(
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork,
        ICurrentTenantService tenantService,
        AppDbContext? context = null,
        ICompanyBranchAuthorizationService? authService = null,
        ICurrentUserService? currentUserService = null)
    {
        _customerRepository = customerRepository ?? throw new ArgumentNullException(nameof(customerRepository));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _tenantService = tenantService ?? throw new ArgumentNullException(nameof(tenantService));
        _context = context;
        _authService = authService;
        _currentUserService = currentUserService;
    }

    public Task<List<CustomerDto>> GetCustomersAsync(string? search, CancellationToken cancellationToken = default)
        => GetCustomersAsync(search, null, cancellationToken);

    public async Task<List<CustomerDto>> GetCustomersAsync(string? search, Guid? companyId, CancellationToken cancellationToken = default)
    {
        if (companyId.HasValue && companyId.Value != Guid.Empty && _authService != null && _currentUserService?.UserId != null)
        {
            await _authService.EnsureCompanyAccessAsync(_currentUserService.UserId.Value, companyId.Value, cancellationToken);
        }

        var customers = await _customerRepository.SearchCustomersAsync(search, companyId, cancellationToken);

        if (_authService != null && _currentUserService?.UserId != null && _context != null)
        {
            var authorizedCompanies = await _authService.GetAuthorizedCompanyIdsAsync(_currentUserService.UserId.Value, cancellationToken);
            customers = customers
                .Where(c => !c.CompanyId.HasValue || authorizedCompanies.Contains(c.CompanyId.Value))
                .ToList();
        }

        return customers.Select(CustomerMapper.MapToDto).ToList();
    }

    public async Task<CustomerDto> GetCustomerByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var c = await _customerRepository.GetCustomerByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {id} not found.");

        if (c.CompanyId.HasValue && _authService != null && _currentUserService?.UserId != null)
        {
            await _authService.EnsureCompanyAccessAsync(_currentUserService.UserId.Value, c.CompanyId.Value, cancellationToken);
        }

        return CustomerMapper.MapToDto(c);
    }

    public async Task<CustomerDto> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantService.TenantId
            ?? throw new InvalidOperationException("No active tenant context found.");

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Customer display name is required.");

        if (string.IsNullOrWhiteSpace(request.Phone))
            throw new ArgumentException("Customer mobile number is required.");

        if (request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty && _authService != null && _currentUserService?.UserId != null)
        {
            await _authService.EnsureCompanyAccessAsync(_currentUserService.UserId.Value, request.CompanyId.Value, cancellationToken);
        }

        var normalizedGstin = GstinValidator.Normalize(request.GSTIN);
        if (!string.IsNullOrWhiteSpace(normalizedGstin) && !GstinValidator.IsValidFormat(normalizedGstin))
        {
            throw new ArgumentException("Invalid GSTIN format. Must be a 15-character GSTIN.");
        }

        var count = await _customerRepository.CountAsync(null, cancellationToken);
        var code = string.IsNullOrWhiteSpace(request.Code) ? $"CUST-{(count + 1):D4}" : request.Code.Trim().ToUpperInvariant();

        var primaryBillingAddress = !string.IsNullOrWhiteSpace(request.BillingAddress)
            ? request.BillingAddress.Trim()
            : request.Address?.Trim();

        var resolvedDeliveryAddress = !string.IsNullOrWhiteSpace(request.DeliveryAddress)
            ? request.DeliveryAddress.Trim()
            : (!string.IsNullOrWhiteSpace(primaryBillingAddress) ? primaryBillingAddress : request.RegisteredAddress?.Trim());

        var normalizedPhone = request.Phone.Trim();
        if (_context != null)
        {
            var duplicateCustomer = await _context.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.TenantId == tenantId &&
                    !c.IsDeleted &&
                    c.IsActive &&
                    (c.Phone == normalizedPhone ||
                     (!string.IsNullOrWhiteSpace(normalizedGstin) && c.GSTIN == normalizedGstin)),
                    cancellationToken);

            if (duplicateCustomer != null)
            {
                throw new InvalidOperationException(
                    $"Customer '{duplicateCustomer.Name}' ({duplicateCustomer.Code}) already exists in the centralized directory with this phone or GSTIN. Please reuse the existing customer.");
            }
        }

        var stateCode = !string.IsNullOrWhiteSpace(request.StateCode)
            ? request.StateCode.Trim()
            : (!string.IsNullOrWhiteSpace(normalizedGstin) && normalizedGstin.Length >= 2 ? normalizedGstin[..2] : null);

        var customer = new Customer
        {
            TenantId = tenantId,
            CompanyId = request.CompanyId.HasValue && request.CompanyId.Value != Guid.Empty ? request.CompanyId.Value : null,
            Code = code,
            Name = request.Name.Trim(),
            LegalName = request.LegalName?.Trim(),
            TradeName = request.TradeName?.Trim(),
            CustomerType = request.CustomerType == 0
                ? (!string.IsNullOrWhiteSpace(normalizedGstin) ? CustomerType.RegisteredB2B : CustomerType.UnregisteredRetail)
                : request.CustomerType,
            ContactPerson = request.ContactPerson?.Trim(),
            Phone = normalizedPhone,
            Email = request.Email?.Trim(),
            GSTIN = string.IsNullOrWhiteSpace(normalizedGstin) ? null : normalizedGstin,
            RegisteredAddress = request.RegisteredAddress?.Trim(),
            Address = primaryBillingAddress,
            DeliveryAddress = resolvedDeliveryAddress,
            District = request.District?.Trim(),
            City = request.City?.Trim(),
            State = request.State?.Trim(),
            StateCode = stateCode,
            Pincode = request.Pincode?.Trim(),
            CreditLimit = request.CreditLimit,
            CreditDays = request.CreditDays > 0 ? request.CreditDays : 30,
            IsCreditBlocked = request.IsCreditBlocked,
            OutstandingBalance = 0m,
            IsActive = true,
            VerificationStatus = GstinVerificationStatus.NotYetVerified
        };

        await _customerRepository.AddAsync(customer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await AttachVerificationHistoryIfProvidedAsync(customer, request.VerificationHistoryId, cancellationToken);

        return CustomerMapper.MapToDto(customer);
    }

    public async Task<CustomerDto> UpdateCustomerAsync(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantService.TenantId
            ?? throw new InvalidOperationException("No active tenant context found.");

        if (_context == null)
            throw new InvalidOperationException("Database context is required for updating customer records.");

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {id} not found.");

        if (customer.CompanyId.HasValue && _authService != null && _currentUserService?.UserId != null)
        {
            await _authService.EnsureCompanyAccessAsync(_currentUserService.UserId.Value, customer.CompanyId.Value, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Customer display name is required.");

        if (string.IsNullOrWhiteSpace(request.Phone))
            throw new ArgumentException("Customer mobile number is required.");

        var normalizedGstin = GstinValidator.Normalize(request.GSTIN);
        if (!string.IsNullOrWhiteSpace(normalizedGstin) && !GstinValidator.IsValidFormat(normalizedGstin))
        {
            throw new ArgumentException("Invalid GSTIN format. Must be a 15-character GSTIN.");
        }

        var previousGstin = GstinValidator.Normalize(customer.GSTIN);
        var gstinChanged = !string.Equals(previousGstin, normalizedGstin, StringComparison.OrdinalIgnoreCase);

        customer.Name = request.Name.Trim();
        customer.LegalName = request.LegalName?.Trim();
        customer.TradeName = request.TradeName?.Trim();
        if (request.CustomerType != 0)
            customer.CustomerType = request.CustomerType;
        customer.ContactPerson = request.ContactPerson?.Trim();
        customer.Phone = request.Phone.Trim();
        customer.Email = request.Email?.Trim();
        customer.GSTIN = string.IsNullOrWhiteSpace(normalizedGstin) ? null : normalizedGstin;
        var updatedBilling = !string.IsNullOrWhiteSpace(request.BillingAddress)
            ? request.BillingAddress.Trim()
            : request.Address?.Trim();
        customer.RegisteredAddress = request.RegisteredAddress?.Trim();
        customer.Address = updatedBilling;
        customer.DeliveryAddress = !string.IsNullOrWhiteSpace(request.DeliveryAddress)
            ? request.DeliveryAddress.Trim()
            : (!string.IsNullOrWhiteSpace(updatedBilling) ? updatedBilling : customer.RegisteredAddress);
        customer.District = request.District?.Trim();
        customer.City = request.City?.Trim();
        customer.State = request.State?.Trim();
        if (!string.IsNullOrWhiteSpace(request.StateCode))
            customer.StateCode = request.StateCode.Trim();
        else if (!string.IsNullOrWhiteSpace(normalizedGstin) && normalizedGstin.Length >= 2)
            customer.StateCode = normalizedGstin[..2];
        customer.Pincode = request.Pincode?.Trim();
        customer.CreditLimit = request.CreditLimit;
        customer.CreditDays = request.CreditDays > 0 ? request.CreditDays : customer.CreditDays;
        customer.IsCreditBlocked = request.IsCreditBlocked;
        customer.IsActive = request.IsActive;

        if (gstinChanged && !request.VerificationHistoryId.HasValue)
        {
            // Never carry forward stale verification status for a modified GSTIN
            customer.VerificationStatus = GstinVerificationStatus.NotYetVerified;
            customer.GSTINStatus = null;
            customer.TaxpayerType = null;
            customer.RegistrationDate = null;
            customer.CancellationDate = null;
            customer.LastVerifiedAt = null;
            customer.LastVerificationResult = null;
            customer.LastVerificationSource = null;
        }

        await _context.AuditLogs.AddAsync(new AuditLog
        {
            TenantId = tenantId,
            UserId = _currentUserService?.UserId,
            UserName = _currentUserService?.Username,
            Action = "UPDATE_CUSTOMER",
            EntityName = "Customer",
            EntityId = customer.Id.ToString(),
            NewValuesJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                customer.Name,
                customer.LegalName,
                customer.TradeName,
                customer.GSTIN,
                customer.VerificationStatus
            })
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        await AttachVerificationHistoryIfProvidedAsync(customer, request.VerificationHistoryId, cancellationToken);

        return CustomerMapper.MapToDto(customer);
    }

    private async Task AttachVerificationHistoryIfProvidedAsync(
        Customer customer,
        Guid? verificationHistoryId,
        CancellationToken cancellationToken)
    {
        if (!verificationHistoryId.HasValue || verificationHistoryId.Value == Guid.Empty || _context == null)
            return;

        var history = await _context.CustomerGstinVerificationHistories
            .FirstOrDefaultAsync(h => h.Id == verificationHistoryId.Value && h.TenantId == customer.TenantId, cancellationToken);

        if (history == null)
            return;

        if (!string.IsNullOrWhiteSpace(customer.GSTIN) &&
            !string.Equals(history.GstinQueried, customer.GSTIN, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        history.CustomerId = customer.Id;
        customer.LastVerifiedAt = history.VerifiedAt;
        customer.LastVerificationSource = history.Source;
        customer.VerificationStatus = history.VerificationStatus;
        customer.LastVerificationResult = history.ErrorCode == null
            ? history.ResultStatusLabel
            : $"{history.ResultStatusLabel}: {history.ErrorMessage}";

        if (history.VerificationStatus is GstinVerificationStatus.VerifiedActive
            or GstinVerificationStatus.VerifiedSuspended
            or GstinVerificationStatus.VerifiedCancelled
            or GstinVerificationStatus.VerifiedInactive)
        {
            customer.GSTINStatus = history.VerificationStatus switch
            {
                GstinVerificationStatus.VerifiedActive => "Active",
                GstinVerificationStatus.VerifiedSuspended => "Suspended",
                GstinVerificationStatus.VerifiedCancelled => "Cancelled",
                _ => "Inactive"
            };
            customer.TaxpayerType = history.ReturnedTaxpayerType;
            customer.RegistrationDate = history.ReturnedRegistrationDate;
            customer.CancellationDate = history.ReturnedCancellationDate;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
