# Aditya POS Platform Architecture

## Overview
Aditya POS is an enterprise-grade, configurable, multi-tenant Point of Sale (POS) and Inventory Management System designed by **Aditya Skill Gate IT Solution**. It serves multiple retail verticals (paints, electrical, plumbing, hardware, supermarkets, general retail) using a single, unified codebase.

## Architectural Style
- **Pattern:** Modular Monolith
- **Backend:** C# / ASP.NET Core Web API (.NET 7 LTS / .NET 10 LTS compatible)
- **Database:** PostgreSQL (with Row-Level Security, multi-tenant query filters, relational normalization, and audit ledgers)
- **Frontend:** React 18, TypeScript, Vite, Tailwind CSS, TanStack Query, React Hook Form, Lucide Icons
- **Deployment:** Docker & Docker Compose containerized multi-service deployment with Nginx reverse proxy

## Backend Layering
```
src/backend/
├── AdityaPos.Core/            # Domain entities, value objects, enums, interfaces, DTOs
├── AdityaPos.Infrastructure/  # EF Core DbContext, global query filters, token generation, seeders
├── AdityaPos.Api/             # Controllers, ASP.NET Core middleware, Swagger, security pipelines
└── AdityaPos.Tests/           # Automated unit and integration test suite (xUnit)
```

## Security & Multitenancy
1. **Authenticated Context:** Tenant ID is strictly extracted from verified JWT tokens or platform administrative headers (`X-Tenant-ID`).
2. **Global Query Filtering:** Entities implementing `ITenantScoped` automatically filter out all records outside the authenticated tenant.
3. **Audit Ledger:** Inventory mutations and administrative operations generate unalterable audit ledger records.
