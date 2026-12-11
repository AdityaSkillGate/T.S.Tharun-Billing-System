# REACT FRONTEND PERFORMANCE AUDIT
**Framework:** React 18.2 SPA  
**State Management:** React Context (`AuthContext`) + Component Local State  
**UI Library:** Tailwind CSS, Lucide Icons  
**HTTP Client:** Axios with JWT Interceptor

---

## 1. Frontend Critical Findings

### Finding REACT-01: Missing Server-Side Pagination in `ProductsPage.tsx`
- **Location:** `src/frontend/src/pages/catalogue/ProductsPage.tsx` (lines 336-351)
- **Existing Implementation:**
  ```typescript
  const fetchProducts = async () => {
    const params = new URLSearchParams();
    if (search) params.append('search', search);
    if (selectedCategory) params.append('categoryId', selectedCategory);
    if (selectedBrand) params.append('brandId', selectedBrand);

    const res = await api.get(`/products?${params.toString()}`);
    setProducts(res.data);
  };
  ```
- **Problem Identified:**
  The API call omits `page` and `pageSize`. The backend defaults to `page=1, pageSize=50`. As a result:
  1. The user can never view products beyond the first 50 records!
  2. Department counts (`departmentCounts: Record<DepartmentId, number> = { ALL: products.length, ... }`) are calculated on the 50 fetched products instead of the database total.
- **Recommended Solution:**
  1. Add pagination controls (`page`, `pageSize`, `totalCount`, `totalPages`) to `ProductsPage.tsx`.
  2. Read `X-Total-Count` header returned by the backend to render pagination controls.
  3. Support department filtering directly on the backend query or category mapping.
- **Expected Benefit:** Enables browsing millions of products smoothly without UI lag or memory bloat.
- **Risk Level:** Low.

---

### Finding REACT-02: Search Race Conditions (Missing `AbortController` in POS Search)
- **Location:** `src/frontend/src/pages/pos/PosBillingPage.tsx` (lines 145-154 & 264-276)
- **Existing Implementation:**
  ```typescript
  const handleProductSearch = async (query: string) => {
    setIsSearching(true);
    try {
      const res = await api.get('/products/lookup', {
        params: { search: query, branchId: selectedBranchId },
      });
      setSearchResults(res.data);
    } ...
  };
  ```
- **Problem Identified:**
  If a cashier types "asi" (starts search), then quickly types "asian paints" (starts second search), if the first query resolves *after* the second query due to server load, the dropdown displays outdated search results for "asi", confusing the cashier.
- **Recommended Solution:**
  Use `AbortController` inside the `useEffect` cleanup to cancel inflight requests:
  ```typescript
  useEffect(() => {
    if (searchQuery.trim().length < 2) {
      setSearchResults([]);
      return;
    }
    const controller = new AbortController();
    const timer = setTimeout(async () => {
      try {
        const res = await api.get('/products/lookup', {
          params: { search: searchQuery, branchId: selectedBranchId },
          signal: controller.signal
        });
        setSearchResults(res.data);
      } catch (err: any) {
        if (err.name !== 'CanceledError') console.error(err);
      }
    }, 200);
    return () => {
      clearTimeout(timer);
      controller.abort();
    };
  }, [searchQuery, selectedBranchId]);
  ```
- **Expected Benefit:** Zero race conditions, eliminates redundant network processing.
- **Risk Level:** Very Low.

---

### Finding REACT-03: Cart Financial Calculation Re-renders
- **Location:** `src/frontend/src/pages/pos/PosBillingPage.tsx`
- **Existing Implementation:**
  Cart totals (Subtotal, Tax, Discounts, Round-off, Grand Total) are recalculated directly in the component render body without `useMemo`. Every keystroke in customer search, barcode input, or discount percentage triggers full cart recalculations.
- **Recommended Solution:**
  Wrap cart financial calculations in `useMemo`:
  ```typescript
  const cartSummary = useMemo(() => {
    let subTotal = 0;
    let totalTax = 0;
    for (const item of cart) {
      subTotal += item.lineTotal;
      totalTax += (item.taxableAmount * item.taxRatePercentage) / 100;
    }
    const discount = billDiscountAmount || (subTotal * billDiscountPercentage) / 100;
    const grandTotal = Math.round(subTotal - discount);
    return { subTotal, totalTax, discount, grandTotal };
  }, [cart, billDiscountPercentage, billDiscountAmount]);
  ```
- **Expected Benefit:** Smoother UI, zero calculation jitter during typing.
- **Risk Level:** Very Low.

---

### Finding REACT-04: Static Metadata Re-fetching on Every View Change
- **Location:** `ProductsPage.tsx`, `PurchasesPage.tsx`, `PosBillingPage.tsx`
- **Problem Identified:**
  Every time a user switches tabs (from POS to Products, or Products to Reports), `loadFilterData` issues 4 concurrent API calls:
  `api.get('/categories')`, `api.get('/brands')`, `api.get('/units')`, `api.get('/tax-rates')`.
  These tables change infrequently (only when admin adds a new category or brand), yet are re-fetched dozens of times a day.
- **Recommended Solution:**
  Add a lightweight cache in `src/frontend/src/api/client.ts` or in React state/context to cache categories, brands, units, and tax rates with a 10-minute TTL or invalidation on mutation.
- **Expected Benefit:** Eliminates 4 HTTP network requests on every page navigation.
- **Risk Level:** Very Low.
