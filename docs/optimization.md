# EXISTING POS APPLICATION – COMPLETE PERFORMANCE & QUERY OPTIMIZATION

Act as a Senior Full-Stack Performance Engineer, PostgreSQL Database Specialist, Entity Framework Core Expert, ASP.NET Core API Optimization Expert, and React Performance Engineer.

## 1. Project Background

I have already developed a Point of Sale (POS) application using:

- Frontend: React
- Backend: ASP.NET Core / .NET Web API
- ORM: Entity Framework Core
- Database: PostgreSQL
- Authentication: Existing login and authentication implementation

This application is for a retail business selling paints, electrical items, electronics, plumbing materials and other products.

The application has a very large product database, potentially hundreds of thousands or millions of product records.

**IMPORTANT: The application is already developed. Do not rebuild it. Do not change the existing architecture or business logic unnecessarily.**

My requirement is to optimize the existing implementation across all layers.

## 2. First – Analyze the Entire Existing Codebase

Inspect all existing source code and identify:

- React components and API calls.
- ASP.NET Core controllers and services.
- Entity Framework Core queries.
- PostgreSQL tables, indexes and relationships.
- Authentication and authorization implementation.
- Billing and inventory operations.
- Reports and dashboard queries.
- Product search and barcode search.
- Existing pagination and filtering.
- Database connection management.

Identify slow, inefficient, duplicate and unnecessary queries.

Do not assume the code is inefficient without inspecting it.

## 3. PostgreSQL Query Optimization

Analyze and optimize:

- Product search queries.
- Barcode search.
- Product name search.
- Category and brand filtering.
- Stock availability queries.
- Customer and supplier searches.
- Purchase history.
- Sales history.
- Invoice details.
- Daily, monthly and yearly reports.
- Dashboard summary queries.
- Inventory and stock reports.

Requirements:

1. Never load the entire product table into application memory.
2. Implement server-side pagination.
3. Use appropriate PostgreSQL indexes.
4. Analyze existing indexes and identify missing or redundant indexes.
5. Use EXPLAIN ANALYZE for important slow queries where possible.
6. Optimize JOIN operations.
7. Avoid unnecessary subqueries.
8. Avoid SELECT * when only a few columns are required.
9. Use appropriate PostgreSQL data types.
10. Optimize filtering, sorting and searching.
11. Evaluate trigram indexes for product name searches where appropriate.
12. Evaluate full-text search only where it fits the actual search requirements.
13. Optimize queries for large datasets.

Do not add indexes blindly. Verify their usefulness and write the recommended SQL scripts.

## 4. Entity Framework Core Optimization

Inspect every important EF Core query.

Optimize:

- AsNoTracking() for read-only queries.
- Select() projections instead of loading entire entities.
- Avoid unnecessary Include() and ThenInclude().
- Eliminate N+1 query problems.
- Avoid unnecessary database round trips.
- Use asynchronous database operations.
- Implement efficient pagination.
- Avoid client-side filtering when server-side filtering is possible.
- Avoid unnecessary SaveChanges() calls.
- Check DbContext lifetime and connection management.
- Review compiled queries where they provide measurable benefits.
- Check generated SQL for critical queries.

Do not introduce unsafe parallel operations using the same DbContext.

## 5. ASP.NET Core API Optimization

Inspect all API endpoints.

Optimize:

- Product listing APIs.
- Product search APIs.
- Barcode APIs.
- Billing APIs.
- Customer APIs.
- Inventory APIs.
- Purchase APIs.
- Sales reports.
- Dashboard APIs.

Requirements:

- Reduce API response time.
- Return only required fields.
- Implement pagination and filtering.
- Use async/await correctly.
- Avoid duplicate API calls.
- Implement appropriate cancellation tokens.
- Use caching only for suitable data.
- Avoid caching live stock and billing data incorrectly.
- Review connection pooling.
- Review response serialization.
- Add structured performance logging.

## 6. React Frontend Optimization

Inspect all React components and pages.

Optimize:

- Product search.
- Barcode scanning.
- Billing screen.
- Cart management.
- Customer selection.
- Product selection.
- Reports.
- Dashboard.
- API integration.

Requirements:

- Prevent unnecessary component re-renders.
- Use React.memo, useMemo and useCallback only where beneficial.
- Implement debouncing for product search.
- Avoid fetching all products.
- Use server-side pagination.
- Prevent duplicate API requests.
- Lazy-load suitable pages and components.
- Avoid unnecessary state updates.
- Optimize large product lists using virtualization where appropriate.
- Ensure the billing screen remains responsive.

## 7. Billing and Inventory Safety

Performance improvements must never compromise financial or inventory accuracy.

Verify:

- Invoice creation is transaction-safe.
- Stock deduction is atomic.
- Concurrent billing cannot incorrectly overwrite stock.
- Duplicate invoice submissions are prevented.
- Invoice numbers remain unique.
- Failed transactions roll back correctly.
- Decimal precision is maintained for prices, quantities, tax and totals.
- Existing billing and inventory business rules remain unchanged.

Do not change billing calculations without identifying and documenting the reason.

## 8. Performance Testing

Before and after optimization, measure:

- Product search response time.
- Barcode search response time.
- Product listing response time.
- Invoice creation response time.
- Stock update response time.
- Dashboard loading time.
- Sales report response time.
- Database query execution time.

Use actual database execution plans and representative test data wherever possible.

Do not claim performance improvements without measurements.

## 9. Implementation Rules

Follow these rules strictly:

1. Do not rebuild the application.
2. Do not replace React, .NET, EF Core or PostgreSQL.
3. Do not change the existing project architecture unnecessarily.
4. Do not delete existing functionality.
5. Do not change existing database tables or columns without approval.
6. Do not delete or rewrite migrations unnecessarily.
7. Do not modify production data.
8. Do not hardcode credentials or secrets.
9. Preserve existing API contracts unless a change is approved.
10. Keep existing login and authentication functionality working.

## 10. Execution Process

### Step 1 – Audit

First inspect the entire codebase and identify optimization opportunities.

Create:

- PERFORMANCE_AUDIT.md
- DATABASE_QUERY_AUDIT.md
- EF_CORE_AUDIT.md
- REACT_PERFORMANCE_AUDIT.md
- API_PERFORMANCE_AUDIT.md

For every finding, include:
- Existing implementation.
- Problem identified.
- Why it affects performance.
- Recommended solution.
- Files that need modification.
- Expected benefit.
- Risk level.

### Step 2 – Baseline

Measure the existing performance before making changes.

### Step 3 – Optimization

Implement improvements incrementally, starting with the highest-impact issues.

### Step 4 – Testing

Build the frontend and backend. Run existing tests and add tests for optimized functionality.

Verify that billing, login, stock, reports and product search continue working.

### Step 5 – Final Report

Create:

- PERFORMANCE_OPTIMIZATION_REPORT.md
- BEFORE_AFTER_PERFORMANCE.md
- DATABASE_INDEX_RECOMMENDATIONS.sql
- OPTIMIZATION_TEST_RESULTS.md

Show actual before-and-after measurements wherever possible.

**FIRST TASK: Perform the complete audit and baseline measurements. Do not modify source code yet. Present the findings and proposed optimization order. Wait for my approval before implementing changes.**