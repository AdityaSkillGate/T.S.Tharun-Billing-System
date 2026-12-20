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
    private readonly ICurrentTenantService? _currentTenantService;
    private readonly IFeatureAccessService _featureAccessService;

    public TenantConfigurationsController(
        AppDbContext context,
        ICurrentUserService currentUserService,
        ICurrentTenantService? currentTenantService = null,
        IFeatureAccessService? featureAccessService = null)
    {
        _context = context;
        _currentUserService = currentUserService;
        _currentTenantService = currentTenantService;
        _featureAccessService = featureAccessService ?? new AdityaPos.Infrastructure.Services.FeatureAccessService(context, currentUserService);
    }

    private bool IsAdminOrSuperAdmin() =>
        _currentUserService.IsSuperAdmin ||
        _currentUserService.Roles.Any(r =>
            r.Contains("Owner", StringComparison.OrdinalIgnoreCase) ||
            r.Contains("Admin", StringComparison.OrdinalIgnoreCase));

    private Guid? ResolveTargetTenantId(Guid? explicitTenantId)
    {
        if (_currentUserService.IsSuperAdmin)
        {
            return explicitTenantId ?? _currentTenantService?.TenantId ?? _currentUserService.TenantId;
        }
        return _currentUserService.TenantId;
    }

    [HttpGet("templates")]
    public ActionResult<IEnumerable<BusinessProfileTemplate>> GetTemplates()
    {
        return Ok(BusinessProfileTemplate.GetStandardTemplates());
    }

    [HttpGet]
    public async Task<ActionResult<TenantConfigurationDto>> GetCurrentTenantConfiguration([FromQuery] Guid? tenantId)
    {
        var targetTenantId = ResolveTargetTenantId(tenantId);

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
        var targetTenantId = ResolveTargetTenantId(tenantId);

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
        var targetTenantId = ResolveTargetTenantId(tenantId);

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
        var targetTenantId = ResolveTargetTenantId(tenantId);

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
        var targetTenantId = ResolveTargetTenantId(tenantId);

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

    [HttpGet("features/effective")]
    public async Task<ActionResult<EffectiveFeaturesDto>> GetEffectiveFeatures(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? tenantId,
        CancellationToken cancellationToken)
    {
        var targetTenantId = ResolveTargetTenantId(tenantId);
        if (!targetTenantId.HasValue)
            return BadRequest(new { message = "No tenant specified." });

        var effectiveBranchId = branchId.HasValue && branchId.Value != Guid.Empty
            ? branchId
            : _currentUserService.BranchId;

        var result = await _featureAccessService.GetEffectiveFeaturesAsync(targetTenantId.Value, effectiveBranchId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("features")]
    public async Task<ActionResult<BranchFeatureMatrixDto>> GetFeatureMatrix(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? tenantId,
        CancellationToken cancellationToken)
    {
        if (!IsAdminOrSuperAdmin())
            return StatusCode(403, new { message = "Admin or Super Admin access is required to manage feature configuration." });

        var targetTenantId = ResolveTargetTenantId(tenantId);
        if (!targetTenantId.HasValue)
            return BadRequest(new { message = "No tenant specified." });

        var matrix = await _featureAccessService.GetFeatureMatrixAsync(targetTenantId.Value, branchId, cancellationToken);
        return Ok(matrix);
    }

    [HttpPut("features")]
    public async Task<IActionResult> UpdateFeatureMatrix(
        [FromBody] UpdateBranchFeatureSettingsRequest request,
        [FromQuery] Guid? tenantId,
        CancellationToken cancellationToken)
    {
        if (!IsAdminOrSuperAdmin())
            return StatusCode(403, new { message = "Admin or Super Admin access is required to update feature configuration." });

        var targetTenantId = ResolveTargetTenantId(tenantId);
        if (!targetTenantId.HasValue)
            return BadRequest(new { message = "No tenant specified." });

        await _featureAccessService.UpdateFeaturesAsync(targetTenantId.Value, request, cancellationToken);
        var updated = await _featureAccessService.GetFeatureMatrixAsync(targetTenantId.Value, request.BranchId, cancellationToken);
        return Ok(new { message = "Feature access configuration saved successfully.", matrix = updated });
    }

    [HttpGet("database-storage")]
    public async Task<ActionResult<DatabaseStorageStatusDto>> GetDatabaseStorageStatus(CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsSuperAdmin)
        {
            return StatusCode(403, new { message = "Developer Super Admin authorization is required for database storage diagnostics." });
        }

        var dto = await BuildDatabaseStorageStatusAsync(cancellationToken);
        return Ok(dto);
    }

    [HttpPost("database-storage/cleanup")]
    public async Task<ActionResult<DatabaseCleanupResultDto>> OptimizeDatabaseStorage(CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsSuperAdmin)
        {
            return StatusCode(403, new { message = "Developer Super Admin authorization is required to optimize database storage." });
        }

        var before = await BuildDatabaseStorageStatusAsync(cancellationToken);

        var cutoff = DateTime.UtcNow.AddDays(-7);
        var staleTokens = await _context.RefreshTokens
            .Where(t => t.RevokedAt != null || t.ExpiresAt < cutoff)
            .ToListAsync(cancellationToken);

        int deletedCount = staleTokens.Count;
        if (deletedCount > 0)
        {
            _context.RefreshTokens.RemoveRange(staleTokens);
            await _context.SaveChangesAsync(cancellationToken);
        }

        try
        {
            await _context.Database.ExecuteSqlRawAsync("ANALYZE;", cancellationToken);
        }
        catch
        {
            // Ignore if managed database pool restricts ANALYZE on shared roles
        }

        var after = await BuildDatabaseStorageStatusAsync(cancellationToken);
        var freedKb = Math.Max(0m, Math.Round((before.UsedBytes - after.UsedBytes) / 1024m, 2));

        return Ok(new DatabaseCleanupResultDto
        {
            DeletedExpiredTokens = deletedCount,
            FreedEstimatedKb = freedKb,
            Storage = after
        });
    }

    private async Task<DatabaseStorageStatusDto> BuildDatabaseStorageStatusAsync(CancellationToken cancellationToken)
    {
        decimal limitMb = 500m;
        var limitEnv = Environment.GetEnvironmentVariable("DATABASE_STORAGE_LIMIT_MB");
        if (decimal.TryParse(limitEnv, out var parsedLimit) && parsedLimit > 0m)
        {
            limitMb = parsedLimit;
        }

        var rawConnStr = _context.Database.GetConnectionString() ?? string.Empty;
        var csBuilder = new Npgsql.NpgsqlConnectionStringBuilder(rawConnStr);
        var host = csBuilder.Host ?? "localhost";
        var dbName = csBuilder.Database ?? "aditya_pos_db";
        var isSupabase = host.Contains("supabase", StringComparison.OrdinalIgnoreCase);

        long usedBytes = 0;
        string pgVersion = "PostgreSQL 16";
        var topTables = new List<TableStorageMetricDto>();

        var conn = _context.Database.GetDbConnection();
        var shouldClose = conn.State != System.Data.ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(cancellationToken);

        try
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT pg_database_size(current_database()), version();";
                using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken))
                {
                    usedBytes = reader.IsDBNull(0) ? 0L : reader.GetInt64(0);
                    var fullVer = reader.IsDBNull(1) ? "" : reader.GetString(1);
                    pgVersion = fullVer.Split(" on ")[0].Trim();
                }
            }

            using (var tblCmd = conn.CreateCommand())
            {
                tblCmd.CommandText = @"
                    SELECT relname,
                           COALESCE(n_live_tup, 0) AS row_count,
                           ROUND(pg_relation_size(relid) / 1024.0, 1) AS data_kb,
                           ROUND(pg_indexes_size(relid) / 1024.0, 1) AS index_kb,
                           ROUND(pg_total_relation_size(relid) / 1024.0, 1) AS total_kb
                    FROM pg_stat_user_tables
                    ORDER BY pg_total_relation_size(relid) DESC
                    LIMIT 12;";
                using var reader = await tblCmd.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    topTables.Add(new TableStorageMetricDto
                    {
                        TableName = reader.GetString(0),
                        RowCount = reader.GetInt64(1),
                        DataKb = reader.GetDecimal(2),
                        IndexKb = reader.GetDecimal(3),
                        TotalKb = reader.GetDecimal(4)
                    });
                }
            }
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }

        var cutoff = DateTime.UtcNow.AddDays(-7);
        var counts = new DatabaseCoreCountsDto
        {
            Sales = await _context.Sales.IgnoreQueryFilters().LongCountAsync(cancellationToken),
            SaleItems = await _context.SaleItems.IgnoreQueryFilters().LongCountAsync(cancellationToken),
            SalesReturns = await _context.SalesReturns.IgnoreQueryFilters().LongCountAsync(cancellationToken),
            Estimates = await _context.Estimates.IgnoreQueryFilters().LongCountAsync(e => !e.IsDeleted, cancellationToken),
            Products = await _context.Products.IgnoreQueryFilters().LongCountAsync(cancellationToken),
            ProductVariants = await _context.ProductVariants.IgnoreQueryFilters().LongCountAsync(cancellationToken),
            Customers = await _context.Customers.IgnoreQueryFilters().LongCountAsync(cancellationToken),
            StockTransactions = await _context.StockTransactions.IgnoreQueryFilters().LongCountAsync(cancellationToken),
            RefreshTokens = await _context.RefreshTokens.LongCountAsync(cancellationToken),
            ExpiredRefreshTokens = await _context.RefreshTokens.LongCountAsync(t => t.RevokedAt != null || t.ExpiresAt < cutoff, cancellationToken),
            AuditLogs = await _context.AuditLogs.IgnoreQueryFilters().LongCountAsync(cancellationToken)
        };

        var usedMb = Math.Round(usedBytes / (1024m * 1024m), 2);
        var remainingMb = Math.Max(0m, Math.Round(limitMb - usedMb, 2));
        var usagePct = limitMb > 0 ? Math.Min(100m, Math.Round((usedMb / limitMb) * 100m, 2)) : 0m;
        var statusLevel = usagePct >= 90m ? "Critical" : (usagePct >= 70m ? "Warning" : "Healthy");

        // At ~8 KB indexed footprint per average 5-item bill (128 bills per MB)
        var estimatedRemainingBills = (long)Math.Floor(remainingMb * 128m);

        return new DatabaseStorageStatusDto
        {
            Provider = isSupabase ? "Supabase Cloud PostgreSQL" : "Local PostgreSQL",
            IsSupabase = isSupabase,
            Host = host,
            DatabaseName = dbName,
            PostgresVersion = pgVersion,
            SslEnabled = csBuilder.SslMode != Npgsql.SslMode.Disable && isSupabase,
            UsedBytes = usedBytes,
            UsedMb = usedMb,
            LimitMb = limitMb,
            RemainingMb = remainingMb,
            UsagePercentage = usagePct,
            StatusLevel = statusLevel,
            EstimatedRemainingBills = estimatedRemainingBills,
            Counts = counts,
            TopTables = topTables,
            MeasuredAtUtc = DateTime.UtcNow
        };
    }
}
