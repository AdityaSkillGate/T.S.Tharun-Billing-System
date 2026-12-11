# Tenant Isolation & Multi-Tenancy Architecture

## Tenant Context Resolution
The backend enforces tenant isolation at every layer:

1. **Authentication:**
   - JWT tokens encode `tenant_id` claim for regular tenant users.
   - For Super Admins, optional `X-Tenant-ID` header allows managing or onboarding specific client instances without privilege escalation.
2. **CurrentTenantService:**
   - Injected scoped service holding the authenticated `TenantId`.
3. **EF Core Global Query Filters:**
   - Every entity implementing `ITenantScoped` has an active expression filter:
   ```csharp
   e => CurrentTenantId == null || CurrentTenantId == (Guid?)e.TenantId
   ```
   - Regular tenant queries cannot retrieve or update records belonging to other tenants.
4. **Automated Save Enforcement:**
   - When new records implementing `ITenantScoped` are saved, `SaveChangesAsync` stamps the active `TenantId` automatically if not explicitly provided.

## Test Verification
- `TenantIsolationTests.cs` runs automated test cases verifying that Tenant A cannot read Tenant B branches, and Super Admin can administer all tenants.
