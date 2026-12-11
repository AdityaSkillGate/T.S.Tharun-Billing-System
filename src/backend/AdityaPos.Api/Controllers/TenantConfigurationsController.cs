using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Api.Controllers;

[ApiController]
[Route("api/v1/tenant-configurations")]
[Authorize]
public class TenantConfigurationsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public TenantConfigurationsController(AppDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    [HttpGet("templates")]
    public ActionResult<IEnumerable<BusinessProfileTemplate>> GetTemplates()
    {
        return Ok(BusinessProfileTemplate.GetStandardTemplates());
    }

    [HttpGet]
    public async Task<ActionResult<TenantConfigurationDto>> GetCurrentTenantConfiguration([FromQuery] Guid? tenantId)
    {
        var targetTenantId = _currentUserService.IsSuperAdmin && tenantId.HasValue
            ? tenantId.Value
            : _currentUserService.TenantId;

        if (!targetTenantId.HasValue)
        {
            return BadRequest(new { message = "No tenant specified." });
        }

        var tenant = await _context.Tenants.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == targetTenantId.Value);

        if (tenant == null)
        {
            return NotFound(new { message = "Tenant not found." });
        }

        var taxSetting = await _context.TenantTaxSettings.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.TenantId == targetTenantId.Value);

        var branding = await _context.TenantBrandings.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.TenantId == targetTenantId.Value);

        var inventory = await _context.TenantInventorySettings.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.TenantId == targetTenantId.Value);

        var modules = await _context.TenantModules.IgnoreQueryFilters()
            .Where(m => m.TenantId == targetTenantId.Value)
            .OrderBy(m => m.ModuleName)
            .Select(m => new ModuleSettingDto
            {
                ModuleCode = m.ModuleCode,
                ModuleName = m.ModuleName,
                IsEnabled = m.IsEnabled
            })
            .ToListAsync();

        return Ok(new TenantConfigurationDto
        {
            TenantId = tenant.Id,
            TenantName = tenant.Name,
            BusinessProfile = tenant.ProfileType.ToString(),
            TaxSettings = taxSetting != null ? new TaxSettingsDto
            {
                IsGstRegistered = taxSetting.IsGstRegistered,
                GSTIN = taxSetting.GSTIN,
                LegalBusinessName = taxSetting.LegalBusinessName,
                TradeName = taxSetting.TradeName,
                DefaultDocumentMode = taxSetting.DefaultDocumentMode,
                IsTaxInclusivePricing = taxSetting.IsTaxInclusivePricing,
                IsCompositionScheme = taxSetting.IsCompositionScheme,
                StateCode = taxSetting.StateCode,
                StateName = taxSetting.StateName,
                RequireHsnSummary = taxSetting.RequireHsnSummary
            } : new TaxSettingsDto(),
            Branding = branding != null ? new BrandingSettingsDto
            {
                LogoUrl = branding.LogoUrl,
                HeaderTitle = branding.HeaderTitle,
                SubHeader = branding.SubHeader,
                AddressLine = branding.AddressLine,
                ContactInfo = branding.ContactInfo,
                GstinLabel = branding.GstinLabel,
                FooterNote = branding.FooterNote,
                TermsAndConditions = branding.TermsAndConditions,
                DefaultPrintFormat = branding.DefaultPrintFormat,
                ShowTaxBreakdownOnReceipt = branding.ShowTaxBreakdownOnReceipt,
                ShowBarcodeOnInvoice = branding.ShowBarcodeOnInvoice
            } : new BrandingSettingsDto(),
            InventorySettings = inventory != null ? new InventorySettingsDto
            {
                AllowNegativeStock = inventory.AllowNegativeStock,
                DefaultLowStockThreshold = inventory.DefaultLowStockThreshold,
                AutoGenerateSkuIfEmpty = inventory.AutoGenerateSkuIfEmpty,
                SkuPrefix = inventory.SkuPrefix,
                BarcodeMandatory = inventory.BarcodeMandatory,
                CostingMethod = inventory.CostingMethod
            } : new InventorySettingsDto(),
            Modules = modules
        });
    }

    [HttpPut("modules")]
    public async Task<IActionResult> ToggleModule([FromBody] UpdateModuleToggleRequest request, [FromQuery] Guid? tenantId)
    {
        var targetTenantId = _currentUserService.IsSuperAdmin && tenantId.HasValue
            ? tenantId.Value
            : _currentUserService.TenantId;

        if (!targetTenantId.HasValue) return BadRequest();

        var module = await _context.TenantModules.IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.TenantId == targetTenantId.Value && m.ModuleCode == request.ModuleCode);

        if (module == null)
        {
            module = new TenantModule
            {
                TenantId = targetTenantId.Value,
                ModuleCode = request.ModuleCode,
                ModuleName = request.ModuleCode,
                IsEnabled = request.IsEnabled
            };
            _context.TenantModules.Add(module);
        }
        else
        {
            module.IsEnabled = request.IsEnabled;
        }

        await _context.SaveChangesAsync();
        return Ok(new { message = $"Module {request.ModuleCode} updated.", isEnabled = request.IsEnabled });
    }

    [HttpPut("tax-settings")]
    public async Task<IActionResult> UpdateTaxSettings([FromBody] UpdateTaxSettingsRequest request, [FromQuery] Guid? tenantId)
    {
        var targetTenantId = _currentUserService.IsSuperAdmin && tenantId.HasValue
            ? tenantId.Value
            : _currentUserService.TenantId;

        if (!targetTenantId.HasValue) return BadRequest();

        var taxSetting = await _context.TenantTaxSettings.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.TenantId == targetTenantId.Value);

        if (taxSetting == null)
        {
            taxSetting = new TenantTaxSetting { TenantId = targetTenantId.Value };
            _context.TenantTaxSettings.Add(taxSetting);
        }

        taxSetting.IsGstRegistered = request.IsGstRegistered;
        taxSetting.GSTIN = request.GSTIN;
        taxSetting.LegalBusinessName = request.LegalBusinessName;
        taxSetting.TradeName = request.TradeName;
        taxSetting.DefaultDocumentMode = request.DefaultDocumentMode;
        taxSetting.IsTaxInclusivePricing = request.IsTaxInclusivePricing;
        taxSetting.IsCompositionScheme = request.IsCompositionScheme;
        taxSetting.StateCode = request.StateCode;
        taxSetting.StateName = request.StateName;
        taxSetting.RequireHsnSummary = request.RequireHsnSummary;

        await _context.SaveChangesAsync();
        return Ok(new { message = "Tax settings updated successfully." });
    }

    [HttpPut("branding")]
    public async Task<IActionResult> UpdateBranding([FromBody] UpdateBrandingRequest request, [FromQuery] Guid? tenantId)
    {
        var targetTenantId = _currentUserService.IsSuperAdmin && tenantId.HasValue
            ? tenantId.Value
            : _currentUserService.TenantId;

        if (!targetTenantId.HasValue) return BadRequest();

        var branding = await _context.TenantBrandings.IgnoreQueryFilters()
            .FirstOrDefaultAsync(b => b.TenantId == targetTenantId.Value);

        if (branding == null)
        {
            branding = new TenantBranding { TenantId = targetTenantId.Value };
            _context.TenantBrandings.Add(branding);
        }

        branding.LogoUrl = request.LogoUrl;
        branding.HeaderTitle = request.HeaderTitle;
        branding.SubHeader = request.SubHeader;
        branding.AddressLine = request.AddressLine;
        branding.ContactInfo = request.ContactInfo;
        branding.GstinLabel = request.GstinLabel;
        branding.FooterNote = request.FooterNote;
        branding.TermsAndConditions = request.TermsAndConditions;
        branding.DefaultPrintFormat = request.DefaultPrintFormat;
        branding.ShowTaxBreakdownOnReceipt = request.ShowTaxBreakdownOnReceipt;
        branding.ShowBarcodeOnInvoice = request.ShowBarcodeOnInvoice;

        await _context.SaveChangesAsync();
        return Ok(new { message = "Branding settings updated successfully." });
    }

    [HttpPut("inventory-settings")]
    public async Task<IActionResult> UpdateInventorySettings([FromBody] UpdateInventorySettingsRequest request, [FromQuery] Guid? tenantId)
    {
        var targetTenantId = _currentUserService.IsSuperAdmin && tenantId.HasValue
            ? tenantId.Value
            : _currentUserService.TenantId;

        if (!targetTenantId.HasValue) return BadRequest();

        var inv = await _context.TenantInventorySettings.IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.TenantId == targetTenantId.Value);

        if (inv == null)
        {
            inv = new TenantInventorySetting { TenantId = targetTenantId.Value };
            _context.TenantInventorySettings.Add(inv);
        }

        inv.AllowNegativeStock = request.AllowNegativeStock;
        inv.DefaultLowStockThreshold = request.DefaultLowStockThreshold;
        inv.AutoGenerateSkuIfEmpty = request.AutoGenerateSkuIfEmpty;
        inv.SkuPrefix = request.SkuPrefix;
        inv.BarcodeMandatory = request.BarcodeMandatory;
        inv.CostingMethod = request.CostingMethod;

        await _context.SaveChangesAsync();
        return Ok(new { message = "Inventory settings updated successfully." });
    }
}
