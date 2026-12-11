# ASP.NET CORE API PERFORMANCE AUDIT
**Framework:** ASP.NET Core 7.0 Web API  
**Server:** Kestrel on Alpine Linux Docker Container  
**Reverse Proxy:** Nginx / Docker port forwarding (5000:80)

---

## 1. Web API Critical Findings

### Finding API-01: Uncached Static Reference Endpoints
- **Location:** `CategoriesController`, `BrandsController`, `UnitsController`, `TaxRatesController`
- **Existing Implementation:**
  Every HTTP GET to `/api/v1/categories`, `/api/v1/brands`, `/api/v1/units`, `/api/v1/tax-rates` queries PostgreSQL with `AsQueryable()` and serializes the full list.
- **Problem Identified:**
  In a multi-user store with multiple POS terminals, cashiers and inventory staff repeatedly hit these endpoints. Since category and tax rate definitions rarely change during a business day, hitting the database on every page navigation is inefficient.
- **Recommended Solution:**
  1. Add `IMemoryCache` caching with sliding expiration (e.g. 15 minutes) partitioned by `TenantId`.
  2. Invalidate cache when `CreateCategory`, `CreateBrand`, or `CreateUnit` is invoked.
  3. Include HTTP cache headers (`Cache-Control: private, max-age=600`).
- **Expected Benefit:** Database hits for metadata drop to near zero. Response time drops from ~25ms to < 2ms directly from in-memory cache.
- **Risk Level:** Very Low.

---

### Finding API-02: `CancellationToken` Propagation in Controllers
- **Location:** `ProductsController`, `InventoryController`, `CustomersController`
- **Existing Implementation:**
  Controller actions omit `CancellationToken cancellationToken` parameter or do not pass it down to services:
  ```csharp
  [HttpGet]
  public async Task<ActionResult<IEnumerable<ProductListItemDto>>> GetProducts(...)
  {
      var (products, total) = await _productService.GetProductsAsync(...); // Missing cancellationToken!
  }
  ```
- **Problem Identified:**
  If a user navigates away or cancels a search while a database query is running, the database and server continue executing the query to completion, wasting CPU and DB connection pool slots.
- **Recommended Solution:**
  Accept `CancellationToken cancellationToken` on all controller actions and forward it to all repository and EF Core async methods.
- **Expected Benefit:** Aborted client requests immediately terminate database execution, releasing server resources.
- **Risk Level:** Very Low.

---

### Finding API-03: Missing GZIP / Brotli Response Compression
- **Location:** `Program.cs`
- **Existing Implementation:**
  No `app.UseResponseCompression()` middleware is registered in `Program.cs`.
- **Problem Identified:**
  Large JSON payloads (such as product search results, inventory valuation tables, and sales reports) are returned uncompressed as raw JSON text.
- **Recommended Solution:**
  Enable ASP.NET Core Response Compression middleware for application/json responses:
  ```csharp
  builder.Services.AddResponseCompression(options => {
      options.EnableForHttps = true;
      options.Providers.Add<BrotliCompressionProvider>();
      options.Providers.Add<GzipCompressionProvider>();
  });
  ...
  app.UseResponseCompression();
  ```
- **Expected Benefit:** 60-80% reduction in JSON payload transfer size over the network.
- **Risk Level:** Very Low.

---

### Finding API-04: Structured Performance & Slow Query Logging
- **Location:** `Program.cs`, `Middlewares.cs`
- **Existing Implementation:**
  No centralized request timing middleware or slow query alert logger.
- **Problem Identified:**
  Slow API calls (e.g., queries taking > 500ms) are not systematically logged or tagged with duration in application telemetry.
- **Recommended Solution:**
  Add a lightweight `RequestPerformanceMiddleware` that logs warnings for any API request exceeding 300ms with endpoint path, query parameters, and user id.
- **Expected Benefit:** Instant visibility into production performance hotspots.
- **Risk Level:** Very Low.
