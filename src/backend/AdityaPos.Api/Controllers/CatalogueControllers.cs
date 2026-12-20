using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public CategoriesController(AppDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategories()
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .Include(c => c.SubCategories)
            .Include(c => c.Products)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Code = c.Code,
                Description = c.Description,
                IsActive = c.IsActive,
                ProductsCount = c.Products.Count,
                SubCategories = c.SubCategories.Select(s => new SubCategoryDto
                {
                    Id = s.Id,
                    CategoryId = s.CategoryId,
                    Name = s.Name,
                    Code = s.Code,
                    IsActive = s.IsActive
                }).ToList()
            })
            .ToListAsync();

        return Ok(categories);
    }

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> CreateCategory([FromBody] CreateCategoryRequest request)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue) return BadRequest(new { message = "No active tenant." });

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name)) return BadRequest(new { message = "Category name is required." });

        var code = string.IsNullOrWhiteSpace(request.Code)
            ? BuildShortCode(name, "CAT")
            : request.Code.Trim().ToUpperInvariant();

        if (await _context.Categories.AnyAsync(c => c.Code.ToLower() == code.ToLower()))
        {
            code = $"{code}-{Guid.NewGuid().ToString()[..3].ToUpperInvariant()}";
            if (!string.IsNullOrWhiteSpace(request.Code))
                return BadRequest(new { message = $"Category code '{request.Code}' already exists." });
        }

        var category = new Category
        {
            TenantId = tenantId.Value,
            Name = name,
            Code = code,
            Description = request.Description,
            IsActive = true
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        return Ok(new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Code = category.Code,
            Description = category.Description,
            IsActive = category.IsActive,
            ProductsCount = 0
        });
    }

    [HttpPost("subcategories")]
    public async Task<ActionResult<SubCategoryDto>> CreateSubCategory([FromBody] CreateSubCategoryRequest request)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue) return BadRequest(new { message = "No active tenant." });

        var subCategory = new SubCategory
        {
            TenantId = tenantId.Value,
            CategoryId = request.CategoryId,
            Name = request.Name,
            Code = request.Code.ToUpper(),
            IsActive = true
        };

        _context.SubCategories.Add(subCategory);
        await _context.SaveChangesAsync();

        return Ok(new SubCategoryDto
        {
            Id = subCategory.Id,
            CategoryId = subCategory.CategoryId,
            Name = subCategory.Name,
            Code = subCategory.Code,
            IsActive = subCategory.IsActive
        });
    }

    private static string BuildShortCode(string name, string fallback)
    {
        var cleaned = new string(name.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        if (string.IsNullOrWhiteSpace(cleaned)) return $"{fallback}-{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}";
        return cleaned.Length > 10 ? cleaned[..10] : cleaned;
    }
}

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class BrandsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public BrandsController(AppDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BrandDto>>> GetBrands()
    {
        var brands = await _context.Brands
            .AsNoTracking()
            .Include(b => b.Products)
            .OrderBy(b => b.Name)
            .Select(b => new BrandDto
            {
                Id = b.Id,
                Name = b.Name,
                Code = b.Code,
                Description = b.Description,
                IsActive = b.IsActive,
                ProductsCount = b.Products.Count
            })
            .ToListAsync();

        return Ok(brands);
    }

    [HttpPost]
    public async Task<ActionResult<BrandDto>> CreateBrand([FromBody] CreateBrandRequest request)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue) return BadRequest(new { message = "No active tenant." });

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name)) return BadRequest(new { message = "Brand name is required." });

        var code = string.IsNullOrWhiteSpace(request.Code)
            ? new string(name.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray())
            : request.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code)) code = $"BRD{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}";
        if (code.Length > 12) code = code[..12];

        if (await _context.Brands.AnyAsync(b => b.Code.ToLower() == code.ToLower()))
        {
            if (!string.IsNullOrWhiteSpace(request.Code))
                return BadRequest(new { message = $"Brand code '{request.Code}' already exists." });
            code = $"{code[..Math.Min(code.Length, 8)]}{Guid.NewGuid().ToString()[..3].ToUpperInvariant()}";
        }

        var brand = new Brand
        {
            TenantId = tenantId.Value,
            Name = name,
            Code = code,
            Description = request.Description,
            IsActive = true
        };

        _context.Brands.Add(brand);
        await _context.SaveChangesAsync();

        return Ok(new BrandDto
        {
            Id = brand.Id,
            Name = brand.Name,
            Code = brand.Code,
            Description = brand.Description,
            IsActive = brand.IsActive,
            ProductsCount = 0
        });
    }
}

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class UnitsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public UnitsController(AppDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UnitDto>>> GetUnits()
    {
        var units = await _context.Units
            .AsNoTracking()
            .OrderBy(u => u.Name)
            .Select(u => new UnitDto
            {
                Id = u.Id,
                Name = u.Name,
                Code = u.Code,
                Symbol = u.Symbol,
                AllowDecimals = u.AllowDecimals,
                DecimalPlaces = u.DecimalPlaces,
                IsActive = u.IsActive
            })
            .ToListAsync();

        return Ok(units);
    }

    [HttpPost]
    public async Task<ActionResult<UnitDto>> CreateUnit([FromBody] CreateUnitRequest request)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue) return BadRequest(new { message = "No active tenant." });

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name)) return BadRequest(new { message = "Unit name is required." });

        var symbol = string.IsNullOrWhiteSpace(request.Symbol) ? name : request.Symbol.Trim();
        var code = string.IsNullOrWhiteSpace(request.Code)
            ? new string(symbol.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray())
            : request.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code)) code = $"U{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}";

        var unit = new Unit
        {
            TenantId = tenantId.Value,
            Name = name,
            Code = code,
            Symbol = symbol,
            AllowDecimals = request.AllowDecimals,
            DecimalPlaces = request.DecimalPlaces,
            IsActive = true
        };

        _context.Units.Add(unit);
        await _context.SaveChangesAsync();

        return Ok(new UnitDto
        {
            Id = unit.Id,
            Name = unit.Name,
            Code = unit.Code,
            Symbol = unit.Symbol,
            AllowDecimals = unit.AllowDecimals,
            DecimalPlaces = unit.DecimalPlaces,
            IsActive = unit.IsActive
        });
    }
}

[ApiController]
[Route("api/v1/tax-rates")]
[Authorize]
public class TaxRatesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public TaxRatesController(AppDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TaxRateDto>>> GetTaxRates()
    {
        var rates = await _context.TaxRates
            .AsNoTracking()
            .OrderBy(t => t.RatePercentage)
            .Select(t => new TaxRateDto
            {
                Id = t.Id,
                Name = t.Name,
                RatePercentage = t.RatePercentage,
                CgstRate = t.CgstRate,
                SgstRate = t.SgstRate,
                IgstRate = t.IgstRate,
                HsnCode = t.HsnCode,
                IsActive = t.IsActive
            })
            .ToListAsync();

        return Ok(rates);
    }

    [HttpPost]
    public async Task<ActionResult<TaxRateDto>> CreateTaxRate([FromBody] CreateTaxRateRequest request)
    {
        var tenantId = _currentUserService.TenantId;
        if (!tenantId.HasValue) return BadRequest(new { message = "No active tenant." });

        var half = request.RatePercentage / 2.0m;
        var taxRate = new TaxRate
        {
            TenantId = tenantId.Value,
            Name = request.Name,
            RatePercentage = request.RatePercentage,
            CgstRate = half,
            SgstRate = half,
            IgstRate = request.RatePercentage,
            HsnCode = request.HsnCode,
            IsActive = true
        };

        _context.TaxRates.Add(taxRate);
        await _context.SaveChangesAsync();

        return Ok(new TaxRateDto
        {
            Id = taxRate.Id,
            Name = taxRate.Name,
            RatePercentage = taxRate.RatePercentage,
            CgstRate = taxRate.CgstRate,
            SgstRate = taxRate.SgstRate,
            IgstRate = taxRate.IgstRate,
            HsnCode = taxRate.HsnCode,
            IsActive = taxRate.IsActive
        });
    }
}
