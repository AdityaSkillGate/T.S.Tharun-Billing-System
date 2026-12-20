using AdityaPos.Core.DTOs;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Interfaces;
using AdityaPos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AdityaPos.Infrastructure.Services;

public class FeatureAccessService : IFeatureAccessService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public FeatureAccessService(AppDbContext context, ICurrentUserService currentUserService)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _currentUserService = currentUserService ?? throw new ArgumentNullException(nameof(currentUserService));
    }

    public async Task<bool> IsEnabledAsync(Guid tenantId, Guid? branchId, string featureKey, CancellationToken cancellationToken = default)
    {
        if (!PosFeatureCatalog.ByKey.TryGetValue(featureKey, out var def))
        {
            return true;
        }

        var settings = await _context.BranchFeatureSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => !s.IsDeleted
                && s.TenantId == tenantId
                && s.FeatureKey == def.Key
                && (s.BranchId == null || (branchId.HasValue && s.BranchId == branchId.Value)))
            .ToListAsync(cancellationToken);

        if (branchId.HasValue && branchId.Value != Guid.Empty)
        {
            var branchOverride = settings.FirstOrDefault(s => s.BranchId == branchId.Value);
            if (branchOverride != null) return branchOverride.IsEnabled;
        }

        var globalSetting = settings.FirstOrDefault(s => s.BranchId == null);
        return globalSetting?.IsEnabled ?? def.DefaultEnabled;
    }

    public async Task EnsureEnabledAsync(Guid tenantId, Guid? branchId, string featureKey, CancellationToken cancellationToken = default)
    {
        // Platform Super Admin always retains access so they can administer locked tenants.
        if (_currentUserService.IsSuperAdmin)
            return;

        var enabled = await IsEnabledAsync(tenantId, branchId, featureKey, cancellationToken);
        if (!enabled)
        {
            var label = PosFeatureCatalog.ByKey.TryGetValue(featureKey, out var def) ? def.Label : featureKey;
            throw new UnauthorizedAccessException($"Feature '{label}' is disabled by administrator configuration for this branch.");
        }
    }

    public async Task<EffectiveFeaturesDto> GetEffectiveFeaturesAsync(Guid tenantId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var resolvedBranchId = branchId.HasValue && branchId.Value != Guid.Empty ? branchId : null;
        var settings = await _context.BranchFeatureSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => !s.IsDeleted
                && s.TenantId == tenantId
                && (s.BranchId == null || (resolvedBranchId.HasValue && s.BranchId == resolvedBranchId.Value)))
            .ToListAsync(cancellationToken);

        var globalMap = settings
            .Where(s => s.BranchId == null)
            .ToDictionary(s => s.FeatureKey, s => s.IsEnabled, StringComparer.OrdinalIgnoreCase);

        var branchMap = resolvedBranchId.HasValue
            ? settings
                .Where(s => s.BranchId == resolvedBranchId.Value)
                .ToDictionary(s => s.FeatureKey, s => s.IsEnabled, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        var result = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var def in PosFeatureCatalog.All)
        {
            if (branchMap.TryGetValue(def.Key, out var bVal))
                result[def.Key] = bVal;
            else if (globalMap.TryGetValue(def.Key, out var gVal))
                result[def.Key] = gVal;
            else
                result[def.Key] = def.DefaultEnabled;
        }

        return new EffectiveFeaturesDto
        {
            BranchId = resolvedBranchId,
            Features = result
        };
    }

    public async Task<BranchFeatureMatrixDto> GetFeatureMatrixAsync(Guid tenantId, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var resolvedBranchId = branchId.HasValue && branchId.Value != Guid.Empty ? branchId : null;
        string? branchName = null;
        if (resolvedBranchId.HasValue)
        {
            var branch = await _context.Branches
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == resolvedBranchId.Value && b.TenantId == tenantId, cancellationToken);
            branchName = branch?.Name;
        }

        var settings = await _context.BranchFeatureSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => !s.IsDeleted
                && s.TenantId == tenantId
                && (s.BranchId == null || (resolvedBranchId.HasValue && s.BranchId == resolvedBranchId.Value)))
            .ToListAsync(cancellationToken);

        var globalMap = settings
            .Where(s => s.BranchId == null)
            .ToDictionary(s => s.FeatureKey, s => s.IsEnabled, StringComparer.OrdinalIgnoreCase);

        var branchMap = resolvedBranchId.HasValue
            ? settings
                .Where(s => s.BranchId == resolvedBranchId.Value)
                .ToDictionary(s => s.FeatureKey, s => s.IsEnabled, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        var features = PosFeatureCatalog.All.Select(def =>
        {
            var globalEnabled = globalMap.TryGetValue(def.Key, out var gVal) ? gVal : def.DefaultEnabled;
            var hasOverride = branchMap.TryGetValue(def.Key, out var bVal);
            return new FeatureDefinitionDto
            {
                Key = def.Key,
                Category = def.Category,
                Label = def.Label,
                Description = def.Description,
                DefaultEnabled = def.DefaultEnabled,
                IsSuggested = def.IsSuggested,
                GlobalEnabled = globalEnabled,
                HasBranchOverride = hasOverride,
                EffectiveEnabled = hasOverride ? bVal : globalEnabled
            };
        }).ToList();

        return new BranchFeatureMatrixDto
        {
            TenantId = tenantId,
            BranchId = resolvedBranchId,
            BranchName = branchName,
            Features = features
        };
    }

    public async Task UpdateFeaturesAsync(Guid tenantId, UpdateBranchFeatureSettingsRequest request, CancellationToken cancellationToken = default)
    {
        var resolvedBranchId = request.BranchId.HasValue && request.BranchId.Value != Guid.Empty ? request.BranchId : null;
        var existingRows = await _context.BranchFeatureSettings
            .IgnoreQueryFilters()
            .Where(s => s.TenantId == tenantId && s.BranchId == resolvedBranchId)
            .ToListAsync(cancellationToken);

        var existingMap = existingRows
            .GroupBy(s => s.FeatureKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var item in request.Features)
        {
            if (string.IsNullOrWhiteSpace(item.FeatureKey) || !PosFeatureCatalog.ByKey.TryGetValue(item.FeatureKey, out var def))
                continue;

            existingMap.TryGetValue(def.Key, out var existing);

            if (resolvedBranchId.HasValue && item.IsEnabled == null)
            {
                // Clear branch override so it inherits the global default
                if (existing != null)
                {
                    existing.IsDeleted = true;
                    existing.UpdatedAt = DateTime.UtcNow;
                }
                continue;
            }

            var targetValue = item.IsEnabled ?? def.DefaultEnabled;
            if (existing == null)
            {
                _context.BranchFeatureSettings.Add(new BranchFeatureSetting
                {
                    TenantId = tenantId,
                    BranchId = resolvedBranchId,
                    FeatureKey = def.Key,
                    IsEnabled = targetValue,
                    IsDeleted = false
                });
            }
            else
            {
                existing.IsEnabled = targetValue;
                existing.IsDeleted = false;
                existing.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
