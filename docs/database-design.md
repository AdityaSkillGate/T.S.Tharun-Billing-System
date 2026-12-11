# Database Design & Schema Specification

## Schema Design Principles
1. **Relational Normalization:** 3NF normalization with explicit primary keys (`UUID` as `Guid`), foreign key constraints, and unique indices.
2. **Multi-Tenancy Isolation:** All tenant-scoped entities implement `ITenantScoped` with mandatory `TenantId` foreign key and compound indexing (`TenantId` + entity code/slug).
3. **Auditability & Soft Deletes:** `CreatedAt`, `UpdatedAt`, and `IsDeleted` on all `BaseEntity` tables.
4. **Financial Accuracy:** Monetary values and decimal quantities use standard `NUMERIC` with defined scales to avoid floating-point errors.

## Phase 1 Core Tables
| Group | Table | Primary Key | Description |
|---|---|---|---|
| Platform | `Tenants` | UUID (`Id`) | Multi-tenant client businesses |
| Organization | `Companies` | UUID (`Id`) | Legal and tax entities (GSTIN, State Code) |
| Organization | `Branches` | UUID (`Id`) | Retail branch locations & independent stock centers |
| Organization | `Counters` | UUID (`Id`) | Billing stations linked to a branch |
| Configuration | `TenantSettings` | UUID (`Id`) | Key-value settings grouped by domain |
| Configuration | `TenantModules` | UUID (`Id`) | Feature flags (GST, Barcode, Credit) |
| Security | `Users` | UUID (`Id`) | Cashiers, managers, tenant owners, super admins |
| Security | `Roles` | UUID (`Id`) | Role definitions (RBAC) |
| Security | `Permissions` | UUID (`Id`) | Fine-grained capability codes |
| Security | `UserRoles` | (UserId, RoleId) | Composite mapping table |
| Security | `RolePermissions` | (RoleId, PermissionId) | Composite mapping table |
| Security | `UserBranchAccesses` | UUID (`Id`) | User branch assignment & default branch |
| Security | `RefreshTokens` | UUID (`Id`) | Cryptographically secure token rotation |
| Audit | `AuditLogs` | UUID (`Id`) | System-wide audit trail |
