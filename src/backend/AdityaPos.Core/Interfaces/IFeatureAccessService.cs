using AdityaPos.Core.DTOs;

namespace AdityaPos.Core.Interfaces;

public interface IFeatureAccessService
{
    Task<bool> IsEnabledAsync(Guid tenantId, Guid? branchId, string featureKey, CancellationToken cancellationToken = default);
    Task EnsureEnabledAsync(Guid tenantId, Guid? branchId, string featureKey, CancellationToken cancellationToken = default);
    Task<EffectiveFeaturesDto> GetEffectiveFeaturesAsync(Guid tenantId, Guid? branchId, CancellationToken cancellationToken = default);
    Task<BranchFeatureMatrixDto> GetFeatureMatrixAsync(Guid tenantId, Guid? branchId, CancellationToken cancellationToken = default);
    Task UpdateFeaturesAsync(Guid tenantId, UpdateBranchFeatureSettingsRequest request, CancellationToken cancellationToken = default);
}
