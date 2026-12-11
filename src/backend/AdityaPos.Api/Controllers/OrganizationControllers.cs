using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class CompaniesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public CompaniesController(AppDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CompanyDto>>> GetCompanies()
    {
        var companies = await _context.Companies
            .Include(c => c.Branches)
            .OrderBy(c => c.LegalName)
            .Select(c => new CompanyDto
            {
                Id = c.Id,
                TenantId = c.TenantId,
                LegalName = c.LegalName,
                TradeName = c.TradeName,
                GSTIN = c.GSTIN,
                PAN = c.PAN,
                AddressLine1 = c.AddressLine1,
                AddressLine2 = c.AddressLine2,
                City = c.City,
                State = c.State,
                StateCode = c.StateCode,
                Pincode = c.Pincode,
                Phone = c.Phone,
                Email = c.Email,
                Currency = c.Currency,
                CurrencySymbol = c.CurrencySymbol,
                BranchesCount = c.Branches.Count(b => b.IsActive)
            })
            .ToListAsync();

        return Ok(companies);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CompanyDto>> GetCompany(Guid id)
    {
        var c = await _context.Companies.Include(c => c.Branches).FirstOrDefaultAsync(c => c.Id == id);
        if (c == null) return NotFound(new { message = $"Company {id} not found." });

        return Ok(new CompanyDto
        {
            Id = c.Id,
            TenantId = c.TenantId,
            LegalName = c.LegalName,
            TradeName = c.TradeName,
            GSTIN = c.GSTIN,
            PAN = c.PAN,
            AddressLine1 = c.AddressLine1,
            AddressLine2 = c.AddressLine2,
            City = c.City,
            State = c.State,
            StateCode = c.StateCode,
            Pincode = c.Pincode,
            Phone = c.Phone,
            Email = c.Email,
            Currency = c.Currency,
            CurrencySymbol = c.CurrencySymbol,
            BranchesCount = c.Branches.Count(b => b.IsActive)
        });
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CompanyDto>> UpdateCompany(Guid id, [FromBody] UpdateCompanyRequest request)
    {
        var company = await _context.Companies.Include(c => c.Branches).FirstOrDefaultAsync(c => c.Id == id);
        if (company == null) return NotFound(new { message = $"Company {id} not found." });

        company.LegalName = request.LegalName;
        company.TradeName = request.TradeName;
        company.GSTIN = request.GSTIN;
        company.PAN = request.PAN;
        company.AddressLine1 = request.AddressLine1;
        company.AddressLine2 = request.AddressLine2;
        company.City = request.City;
        company.State = request.State;
        company.StateCode = request.StateCode;
        company.Pincode = request.Pincode;
        company.Phone = request.Phone;
        company.Email = request.Email;

        await _context.SaveChangesAsync();

        return Ok(new CompanyDto
        {
            Id = company.Id,
            TenantId = company.TenantId,
            LegalName = company.LegalName,
            TradeName = company.TradeName,
            GSTIN = company.GSTIN,
            PAN = company.PAN,
            AddressLine1 = company.AddressLine1,
            AddressLine2 = company.AddressLine2,
            City = company.City,
            State = company.State,
            StateCode = company.StateCode,
            Pincode = company.Pincode,
            Phone = company.Phone,
            Email = company.Email,
            Currency = company.Currency,
            CurrencySymbol = company.CurrencySymbol,
            BranchesCount = company.Branches.Count(b => b.IsActive)
        });
    }

    [HttpPost]
    public async Task<ActionResult<CompanyDto>> CreateCompany([FromBody] CreateCompanyRequest request)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "No active tenant context." });
        }

        var company = new Company
        {
            TenantId = tenantId.Value,
            LegalName = request.LegalName,
            TradeName = request.TradeName,
            GSTIN = request.GSTIN,
            PAN = request.PAN,
            AddressLine1 = request.AddressLine1,
            AddressLine2 = request.AddressLine2,
            City = request.City,
            State = request.State,
            StateCode = request.StateCode,
            Pincode = request.Pincode,
            Phone = request.Phone,
            Email = request.Email,
            Currency = "INR",
            CurrencySymbol = "₹"
        };

        _context.Companies.Add(company);
        await _context.SaveChangesAsync();

        return Ok(new CompanyDto
        {
            Id = company.Id,
            TenantId = company.TenantId,
            LegalName = company.LegalName,
            TradeName = company.TradeName,
            GSTIN = company.GSTIN,
            PAN = company.PAN,
            State = company.State,
            StateCode = company.StateCode,
            City = company.City,
            Phone = company.Phone,
            Email = company.Email,
            Currency = company.Currency,
            CurrencySymbol = company.CurrencySymbol
        });
    }
}

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class BranchesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public BranchesController(AppDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BranchDto>>> GetBranches([FromQuery] Guid? companyId)
    {
        var query = _context.Branches
            .Include(b => b.Company)
            .Include(b => b.Counters)
            .Where(b => b.IsActive);

        if (companyId.HasValue && companyId.Value != Guid.Empty)
        {
            query = query.Where(b => b.CompanyId == companyId.Value);
        }

        var branches = await query
            .OrderBy(b => b.Name)
            .Select(b => new BranchDto
            {
                Id = b.Id,
                TenantId = b.TenantId,
                CompanyId = b.CompanyId,
                CompanyName = b.Company != null ? (b.Company.TradeName ?? b.Company.LegalName) : null,
                CompanyGstin = b.Company != null ? b.Company.GSTIN : null,
                BranchCode = b.BranchCode,
                Name = b.Name,
                IsMainBranch = b.IsMainBranch,
                IsActive = b.IsActive,
                AddressLine1 = b.AddressLine1,
                AddressLine2 = b.AddressLine2,
                City = b.City,
                State = b.State,
                StateCode = b.StateCode,
                Pincode = b.Pincode,
                Phone = b.Phone,
                Email = b.Email,
                InvoicePrefix = b.InvoicePrefix,
                CountersCount = b.Counters.Count(c => c.IsActive)
            })
            .ToListAsync();

        return Ok(branches);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BranchDto>> GetBranch(Guid id)
    {
        var b = await _context.Branches.Include(b => b.Company).Include(b => b.Counters).FirstOrDefaultAsync(b => b.Id == id);
        if (b == null) return NotFound(new { message = $"Branch {id} not found." });

        return Ok(new BranchDto
        {
            Id = b.Id,
            TenantId = b.TenantId,
            CompanyId = b.CompanyId,
            CompanyName = b.Company != null ? (b.Company.TradeName ?? b.Company.LegalName) : null,
            CompanyGstin = b.Company != null ? b.Company.GSTIN : null,
            BranchCode = b.BranchCode,
            Name = b.Name,
            IsMainBranch = b.IsMainBranch,
            IsActive = b.IsActive,
            AddressLine1 = b.AddressLine1,
            AddressLine2 = b.AddressLine2,
            City = b.City,
            State = b.State,
            StateCode = b.StateCode,
            Pincode = b.Pincode,
            Phone = b.Phone,
            Email = b.Email,
            InvoicePrefix = b.InvoicePrefix,
            CountersCount = b.Counters.Count(c => c.IsActive)
        });
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BranchDto>> UpdateBranch(Guid id, [FromBody] UpdateBranchRequest request)
    {
        var branch = await _context.Branches.Include(b => b.Company).Include(b => b.Counters).FirstOrDefaultAsync(b => b.Id == id);
        if (branch == null) return NotFound(new { message = $"Branch {id} not found." });

        branch.Name = request.Name;
        branch.IsMainBranch = request.IsMainBranch;
        branch.IsActive = request.IsActive;
        branch.AddressLine1 = request.AddressLine1;
        branch.AddressLine2 = request.AddressLine2;
        branch.City = request.City;
        branch.State = request.State;
        branch.StateCode = request.StateCode;
        branch.Pincode = request.Pincode;
        branch.Phone = request.Phone;
        branch.Email = request.Email;
        branch.InvoicePrefix = request.InvoicePrefix;

        await _context.SaveChangesAsync();

        return Ok(new BranchDto
        {
            Id = branch.Id,
            TenantId = branch.TenantId,
            CompanyId = branch.CompanyId,
            CompanyName = branch.Company != null ? (branch.Company.TradeName ?? branch.Company.LegalName) : null,
            CompanyGstin = branch.Company != null ? branch.Company.GSTIN : null,
            BranchCode = branch.BranchCode,
            Name = branch.Name,
            IsMainBranch = branch.IsMainBranch,
            IsActive = branch.IsActive,
            AddressLine1 = branch.AddressLine1,
            AddressLine2 = branch.AddressLine2,
            City = branch.City,
            State = branch.State,
            StateCode = branch.StateCode,
            Pincode = branch.Pincode,
            Phone = branch.Phone,
            Email = branch.Email,
            InvoicePrefix = branch.InvoicePrefix,
            CountersCount = branch.Counters.Count(c => c.IsActive)
        });
    }

    [HttpPost]
    public async Task<ActionResult<BranchDto>> CreateBranch([FromBody] CreateBranchRequest request)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "No active tenant context." });
        }

        if (await _context.Branches.AnyAsync(b => b.BranchCode == request.BranchCode))
        {
            return BadRequest(new { message = $"Branch code '{request.BranchCode}' already exists." });
        }

        var branch = new Branch
        {
            TenantId = tenantId.Value,
            CompanyId = request.CompanyId,
            BranchCode = request.BranchCode,
            Name = request.Name,
            IsMainBranch = request.IsMainBranch,
            IsActive = true,
            AddressLine1 = request.AddressLine1,
            AddressLine2 = request.AddressLine2,
            City = request.City,
            State = request.State,
            StateCode = request.StateCode,
            Pincode = request.Pincode,
            Phone = request.Phone,
            Email = request.Email,
            InvoicePrefix = request.InvoicePrefix
        };

        _context.Branches.Add(branch);
        await _context.SaveChangesAsync();

        return Ok(new BranchDto
        {
            Id = branch.Id,
            TenantId = branch.TenantId,
            CompanyId = branch.CompanyId,
            BranchCode = branch.BranchCode,
            Name = branch.Name,
            IsMainBranch = branch.IsMainBranch,
            IsActive = branch.IsActive,
            City = branch.City,
            State = branch.State,
            Phone = branch.Phone,
            InvoicePrefix = branch.InvoicePrefix,
            CountersCount = 0
        });
    }
}

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class CountersController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public CountersController(AppDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CounterDto>>> GetCounters([FromQuery] Guid? branchId)
    {
        var query = _context.Counters
            .Include(c => c.Branch)
                .ThenInclude(b => b!.Company)
            .Where(c => c.IsActive && !c.IsDeleted && c.Branch != null && c.Branch.IsActive && !c.Branch.IsDeleted)
            .AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(c => c.BranchId == branchId.Value);
        }

        var counters = await query
            .OrderBy(c => c.Branch!.Company!.LegalName)
            .ThenBy(c => c.Branch!.BranchCode)
            .ThenBy(c => c.CounterCode)
            .Select(c => new CounterDto
            {
                Id = c.Id,
                TenantId = c.TenantId,
                BranchId = c.BranchId,
                BranchName = c.Branch != null ? c.Branch.Name : "",
                BranchCode = c.Branch != null ? c.Branch.BranchCode : "",
                CompanyId = c.Branch != null ? c.Branch.CompanyId : Guid.Empty,
                CompanyName = c.Branch != null && c.Branch.Company != null ? c.Branch.Company.LegalName : "",
                CounterCode = c.CounterCode,
                Name = c.Name,
                CounterType = c.CounterType,
                IsActive = c.IsActive
            })
            .ToListAsync();

        return Ok(counters);
    }

    [HttpPost]
    public async Task<ActionResult<CounterDto>> CreateCounter([FromBody] CreateCounterRequest request)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue)
        {
            return BadRequest(new { message = "No active tenant context." });
        }

        var branch = await _context.Branches
            .Include(b => b.Company)
            .FirstOrDefaultAsync(b => b.Id == request.BranchId && b.IsActive && !b.IsDeleted);
        if (branch == null)
        {
            return BadRequest(new { message = "Selected branch is inactive or does not exist." });
        }

        if (await _context.Counters.AnyAsync(c => c.BranchId == request.BranchId && c.CounterCode == request.CounterCode && !c.IsDeleted))
        {
            return BadRequest(new { message = $"Counter code '{request.CounterCode}' already exists for this branch." });
        }

        var counter = new Counter
        {
            TenantId = tenantId.Value,
            BranchId = request.BranchId,
            CounterCode = request.CounterCode,
            Name = request.Name,
            CounterType = request.CounterType,
            Description = request.Description,
            IsActive = true
        };

        _context.Counters.Add(counter);
        await _context.SaveChangesAsync();

        return Ok(new CounterDto
        {
            Id = counter.Id,
            TenantId = counter.TenantId,
            BranchId = counter.BranchId,
            BranchName = branch.Name,
            BranchCode = branch.BranchCode,
            CompanyId = branch.CompanyId,
            CompanyName = branch.Company?.LegalName ?? "",
            CounterCode = counter.CounterCode,
            Name = counter.Name,
            CounterType = counter.CounterType,
            IsActive = counter.IsActive
        });
    }
}
