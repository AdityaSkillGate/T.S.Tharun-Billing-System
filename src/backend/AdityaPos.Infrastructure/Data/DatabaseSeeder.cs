using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Core.Entities.Organization;
using AdityaPos.Core.Entities.Purchases;
using AdityaPos.Core.Entities.Sales;
using AdityaPos.Core.Enums;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AdityaPos.Infrastructure.Data;

public class DatabaseSeeder
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(AppDbContext context, IPasswordHasher passwordHasher, ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        // 1. Seed Permissions
        var systemPermissions = new List<Permission>
        {
            new() { Code = "tenants.manage", Category = "Platform", Description = "Manage Tenants and Subscriptions" },
            new() { Code = "companies.manage", Category = "Organization", Description = "Manage Companies and Tax Info" },
            new() { Code = "branches.manage", Category = "Organization", Description = "Manage Branches" },
            new() { Code = "counters.manage", Category = "Organization", Description = "Manage Counters" },
            new() { Code = "users.manage", Category = "Security", Description = "Manage Users and Role Assignments" },
            new() { Code = "roles.manage", Category = "Security", Description = "Manage Roles and Permissions" },
            new() { Code = "products.view", Category = "Products", Description = "View Products and Categories" },
            new() { Code = "products.manage", Category = "Products", Description = "Create and Edit Products" },
            new() { Code = "inventory.view", Category = "Inventory", Description = "View Stock Levels" },
            new() { Code = "inventory.manage", Category = "Inventory", Description = "Stock Adjustments, Counts & Transfers" },
            new() { Code = "purchases.manage", Category = "Purchases", Description = "Purchase Orders and Inward Receipts" },
            new() { Code = "pos.billing", Category = "Sales", Description = "Create Sales, Print Invoices & Collect Payments" },
            new() { Code = "pos.discount", Category = "Sales", Description = "Apply Custom Discounts" },
            new() { Code = "pos.cancel", Category = "Sales", Description = "Cancel Bills and Process Returns" },
            new() { Code = "reports.view", Category = "Reports", Description = "View Financial & Stock Reports" },
            new() { Code = "reports.export", Category = "Reports", Description = "Export Reports to Excel/PDF" },
            new() { Code = "settings.manage", Category = "Settings", Description = "Manage Tenant Settings and Modules" },
        };

        foreach (var perm in systemPermissions)
        {
            if (!await _context.Permissions.AnyAsync(p => p.Code == perm.Code))
            {
                _context.Permissions.Add(perm);
            }
        }
        await _context.SaveChangesAsync();

        var allPermissions = await _context.Permissions.ToListAsync();

        // 2. Seed System Roles
        var superAdminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Platform Super Admin");
        if (superAdminRole == null)
        {
            superAdminRole = new Role
            {
                Name = "Platform Super Admin",
                Description = "Full access to platform administration and tenant management",
                IsSystemRole = true
            };
            _context.Roles.Add(superAdminRole);
            await _context.SaveChangesAsync();
        }

        var tenantOwnerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Tenant Owner");
        if (tenantOwnerRole == null)
        {
            tenantOwnerRole = new Role
            {
                Name = "Tenant Owner",
                Description = "Complete access to tenant organization, billing, stock, and reports",
                IsSystemRole = true
            };
            _context.Roles.Add(tenantOwnerRole);
            await _context.SaveChangesAsync();

            foreach (var perm in allPermissions.Where(p => p.Category != "Platform"))
            {
                _context.RolePermissions.Add(new RolePermission
                {
                    RoleId = tenantOwnerRole.Id,
                    PermissionId = perm.Id
                });
            }
            await _context.SaveChangesAsync();
        }

        var cashierRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Cashier");
        if (cashierRole == null)
        {
            cashierRole = new Role
            {
                Name = "Cashier",
                Description = "POS Billing, cash management and invoice printing",
                IsSystemRole = true
            };
            _context.Roles.Add(cashierRole);
            await _context.SaveChangesAsync();

            var cashierPermCodes = new[] { "products.view", "inventory.view", "pos.billing" };
            foreach (var perm in allPermissions.Where(p => cashierPermCodes.Contains(p.Code)))
            {
                _context.RolePermissions.Add(new RolePermission
                {
                    RoleId = cashierRole.Id,
                    PermissionId = perm.Id
                });
            }
            await _context.SaveChangesAsync();
        }

        // 3. Seed Platform Super Admin User
        var superAdminUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == "superadmin");
        if (superAdminUser == null)
        {
            superAdminUser = new User
            {
                Username = "superadmin",
                Email = "admin@adityapos.com",
                FullName = "Aditya Platform Super Admin",
                PasswordHash = _passwordHasher.HashPassword("AdminPassword@123"),
                IsSuperAdmin = true,
                IsActive = true
            };
            _context.Users.Add(superAdminUser);
            await _context.SaveChangesAsync();

            _context.UserRoles.Add(new UserRole
            {
                UserId = superAdminUser.Id,
                RoleId = superAdminRole.Id
            });
            await _context.SaveChangesAsync();
        }

        // 4. Seed Initial Tenant: TS Tharun Paints
        var tharunTenant = await _context.Tenants.FirstOrDefaultAsync(t => t.Code == "TSTP");
        if (tharunTenant == null)
        {
            tharunTenant = new Tenant
            {
                Name = "TS Tharun Paints",
                Code = "TSTP",
                Slug = "ts-tharun-paints",
                ProfileType = BusinessProfileType.PaintRetail,
                IsActive = true,
                ContactEmail = "contact@tharunpaints.com",
                ContactPhone = "+91 9876543210"
            };
            _context.Tenants.Add(tharunTenant);
            await _context.SaveChangesAsync();

            // Seed Profile Defaults (Modules, Tax, Branding, Inventory) with official GSTIN for T.S. Tharun Paints
            await SeedTenantProfileDefaultsAsync(tharunTenant, "33EXLPS0720R2ZV");

            // Tenant Owner User: tharunadmin
            var tharunOwner = new User
            {
                TenantId = tharunTenant.Id,
                Username = "tharunadmin",
                Email = "owner@tharunpaints.com",
                FullName = "T. S. Sermaraj - Proprietor",
                Phone = "97505 07565",
                PasswordHash = _passwordHasher.HashPassword("TharunOwner@123"),
                IsSuperAdmin = false,
                IsActive = true
            };
            _context.Users.Add(tharunOwner);
            await _context.SaveChangesAsync();

            _context.UserRoles.Add(new UserRole
            {
                UserId = tharunOwner.Id,
                RoleId = tenantOwnerRole.Id
            });

            // Cashier User: tharuncashier
            var cashierUser = new User
            {
                TenantId = tharunTenant.Id,
                Username = "tharuncashier",
                Email = "cashier@tharunpaints.com",
                FullName = "Tharun Paints Cashier 1",
                PasswordHash = _passwordHasher.HashPassword("Cashier@123"),
                IsSuperAdmin = false,
                IsActive = true
            };
            _context.Users.Add(cashierUser);
            await _context.SaveChangesAsync();

            _context.UserRoles.Add(new UserRole
            {
                UserId = cashierUser.Id,
                RoleId = cashierRole.Id
            });

            await _context.SaveChangesAsync();

            // Seed initial catalogue for TS Tharun Paints
            await SeedTenantCatalogueAsync(tharunTenant);
        }

        // 5. Ensure TS Tharun Paints & UniTech Multi-Company and Five Branches configuration
        if (tharunTenant != null)
        {
            await SeedMultiCompanyAndFiveBranchesAsync(tharunTenant);
            await SeedTenantSampleTransactionsAsync(tharunTenant);
            await SeedExtendedMultiBranchDataAsync(tharunTenant);

            var activeFiveBranches = await _context.Branches
                .Where(b => b.TenantId == tharunTenant.Id && b.IsActive && !b.IsDeleted)
                .ToListAsync();
            await SampleBillStockSeeder.SeedAsync(_context, tharunTenant, activeFiveBranches, _logger);
        }
    }

    public async Task SeedTenantProfileDefaultsAsync(Tenant tenant, string? gstin = null)
    {
        var templates = BusinessProfileTemplate.GetStandardTemplates();
        var template = templates.FirstOrDefault(t => t.ProfileType == tenant.ProfileType)
            ?? templates.First(t => t.ProfileType == BusinessProfileType.GeneralRetail);

        // 1. Modules
        var moduleCodes = new[]
        {
            "GST_BILLING", "BARCODE_SCANNING", "MANUAL_SEARCH", "BATCH_EXPIRY",
            "WEIGHING_SCALE", "CUSTOMER_CREDIT", "BRANCH_TRANSFERS", "ADVANCED_REPORTS", "EXCEL_IMPORT"
        };

        foreach (var code in moduleCodes)
        {
            var isDefaultEnabled = template.DefaultModuleCodes.Contains(code);
            _context.TenantModules.Add(new TenantModule
            {
                TenantId = tenant.Id,
                ModuleCode = code,
                ModuleName = FormatModuleName(code),
                IsEnabled = isDefaultEnabled
            });
        }

        // 2. Tax Settings
        _context.TenantTaxSettings.Add(new TenantTaxSetting
        {
            TenantId = tenant.Id,
            IsGstRegistered = !string.IsNullOrEmpty(gstin),
            GSTIN = gstin,
            LegalBusinessName = tenant.Name,
            TradeName = tenant.Name,
            DefaultDocumentMode = template.DefaultDocumentMode,
            IsTaxInclusivePricing = true,
            IsCompositionScheme = false,
            StateCode = "33",
            StateName = "Tamil Nadu",
            RequireHsnSummary = true
        });

        // 3. Branding
        _context.TenantBrandings.Add(new TenantBranding
        {
            TenantId = tenant.Id,
            HeaderTitle = tenant.Name,
            SubHeader = template.DisplayName,
            ContactInfo = tenant.ContactPhone ?? tenant.ContactEmail,
            FooterNote = "Thank you for your business! Goods once sold will not be taken back.",
            DefaultPrintFormat = template.DefaultPrintFormat,
            ShowTaxBreakdownOnReceipt = true,
            ShowBarcodeOnInvoice = true
        });

        // 4. Inventory Settings
        _context.TenantInventorySettings.Add(new TenantInventorySetting
        {
            TenantId = tenant.Id,
            AllowNegativeStock = false,
            DefaultLowStockThreshold = 5.0m,
            AutoGenerateSkuIfEmpty = true,
            SkuPrefix = $"{tenant.Code}-SKU",
            BarcodeMandatory = template.BarcodeMandatory,
            CostingMethod = "FIFO"
        });

        await _context.SaveChangesAsync();
    }

    public async Task SeedTenantCatalogueAsync(Tenant tenant)
    {
        // 1. Tax Rates
        var gst18 = new TaxRate { TenantId = tenant.Id, Name = "GST 18%", RatePercentage = 18.0m, CgstRate = 9.0m, SgstRate = 9.0m, IgstRate = 18.0m, HsnCode = "3209" };
        var gst28 = new TaxRate { TenantId = tenant.Id, Name = "GST 28%", RatePercentage = 28.0m, CgstRate = 14.0m, SgstRate = 14.0m, IgstRate = 28.0m, HsnCode = "3208" };
        var gst12 = new TaxRate { TenantId = tenant.Id, Name = "GST 12%", RatePercentage = 12.0m, CgstRate = 6.0m, SgstRate = 6.0m, IgstRate = 12.0m, HsnCode = "3214" };
        var gst5 = new TaxRate { TenantId = tenant.Id, Name = "GST 5%", RatePercentage = 5.0m, CgstRate = 2.5m, SgstRate = 2.5m, IgstRate = 5.0m, HsnCode = "2522" };
        var gst0 = new TaxRate { TenantId = tenant.Id, Name = "Exempt (0%)", RatePercentage = 0.0m, CgstRate = 0.0m, SgstRate = 0.0m, IgstRate = 0.0m };
        _context.TaxRates.AddRange(gst18, gst28, gst12, gst5, gst0);

        // 2. Units
        var unitLtr = new Unit { TenantId = tenant.Id, Name = "Litre", Code = "LTR", Symbol = "L", AllowDecimals = true, DecimalPlaces = 2 };
        var unitMl = new Unit { TenantId = tenant.Id, Name = "Millilitre", Code = "ML", Symbol = "ml", AllowDecimals = false };
        var unitKg = new Unit { TenantId = tenant.Id, Name = "Kilogram", Code = "KGS", Symbol = "kg", AllowDecimals = true, DecimalPlaces = 3 };
        var unitGm = new Unit { TenantId = tenant.Id, Name = "Gram", Code = "GMS", Symbol = "g", AllowDecimals = false };
        var unitPc = new Unit { TenantId = tenant.Id, Name = "Piece", Code = "PCS", Symbol = "pc", AllowDecimals = false };
        _context.Units.AddRange(unitLtr, unitMl, unitKg, unitGm, unitPc);

        // 3. Brands
        var brandAsian = new Brand { TenantId = tenant.Id, Name = "Asian Paints", Code = "ASIAN", Description = "Asian Paints India" };
        var brandBerger = new Brand { TenantId = tenant.Id, Name = "Berger Paints", Code = "BERGER", Description = "Berger Paints India" };
        var brandNerolac = new Brand { TenantId = tenant.Id, Name = "Kansai Nerolac", Code = "NEROLAC", Description = "Kansai Nerolac Paints" };
        _context.Brands.AddRange(brandAsian, brandBerger, brandNerolac);

        // 4. Categories
        var catInterior = new Category { TenantId = tenant.Id, Name = "Interior Emulsion", Code = "CAT-INT", Description = "Interior Wall Paints" };
        var catExterior = new Category { TenantId = tenant.Id, Name = "Exterior Emulsion", Code = "CAT-EXT", Description = "Exterior Weatherproof Paints" };
        var catEnamel = new Category { TenantId = tenant.Id, Name = "Enamels & Wood Finish", Code = "CAT-ENM", Description = "Metal and Wood Finishes" };
        var catWaterproof = new Category { TenantId = tenant.Id, Name = "Waterproofing", Code = "CAT-WPF", Description = "Roof and Wall Waterproofing" };
        _context.Categories.AddRange(catInterior, catExterior, catEnamel, catWaterproof);

        await _context.SaveChangesAsync();

        // 5. Products & Variants (Asian Paints Royale Luxury Emulsion)
        var prodRoyale = new Product
        {
            TenantId = tenant.Id,
            CategoryId = catInterior.Id,
            BrandId = brandAsian.Id,
            Name = "Royale Luxury Emulsion",
            Code = "PRD-ROYALE-LUX",
            HsnCode = "3209",
            Description = "Ultra luxury interior wall paint with Teflon surface protector"
        };
        _context.Products.Add(prodRoyale);
        await _context.SaveChangesAsync();

        var v1L = new ProductVariant
        {
            TenantId = tenant.Id,
            ProductId = prodRoyale.Id,
            VariantName = "1 Litre - Brilliant White",
            SKU = "ROY-WHT-1L",
            PrimaryBarcode = "8901234001015",
            UnitId = unitLtr.Id,
            TaxRateId = gst18.Id,
            Size = "1 Litre",
            Colour = "Brilliant White",
            PurchasePrice = 520.00m,
            SellingPrice = 650.00m,
            MRP = 690.00m,
            WholesalePrice = 610.00m,
            ReorderLevel = 10.0m
        };

        var v4L = new ProductVariant
        {
            TenantId = tenant.Id,
            ProductId = prodRoyale.Id,
            VariantName = "4 Litre - Brilliant White",
            SKU = "ROY-WHT-4L",
            PrimaryBarcode = "8901234001046",
            UnitId = unitLtr.Id,
            TaxRateId = gst18.Id,
            Size = "4 Litre",
            Colour = "Brilliant White",
            PurchasePrice = 1950.00m,
            SellingPrice = 2450.00m,
            MRP = 2600.00m,
            WholesalePrice = 2300.00m,
            ReorderLevel = 5.0m
        };

        var v10L = new ProductVariant
        {
            TenantId = tenant.Id,
            ProductId = prodRoyale.Id,
            VariantName = "10 Litre - Brilliant White",
            SKU = "ROY-WHT-10L",
            PrimaryBarcode = null, // Demonstrating optional barcode!
            UnitId = unitLtr.Id,
            TaxRateId = gst18.Id,
            Size = "10 Litre",
            Colour = "Brilliant White",
            PurchasePrice = 4650.00m,
            SellingPrice = 5800.00m,
            MRP = 6200.00m,
            WholesalePrice = 5400.00m,
            ReorderLevel = 3.0m
        };

        _context.ProductVariants.AddRange(v1L, v4L, v10L);
        await _context.SaveChangesAsync();

        // Add Barcode record for 1L and 4L
        _context.ProductBarcodes.Add(new ProductBarcode
        {
            TenantId = tenant.Id,
            ProductVariantId = v1L.Id,
            Barcode = "8901234001015",
            BarcodeType = "EAN13",
            IsPrimary = true
        });

        _context.ProductBarcodes.Add(new ProductBarcode
        {
            TenantId = tenant.Id,
            ProductVariantId = v4L.Id,
            Barcode = "8901234001046",
            BarcodeType = "EAN13",
            IsPrimary = true
        });

        // 6. Exterior Product (Asian Paints Apex Ultima)
        var prodApex = new Product
        {
            TenantId = tenant.Id,
            CategoryId = catExterior.Id,
            BrandId = brandAsian.Id,
            Name = "Apex Ultima Weatherproof Emulsion",
            Code = "PRD-APEX-ULT",
            HsnCode = "3209",
            Description = "High durability exterior emulsion with colour stay technology"
        };
        _context.Products.Add(prodApex);
        await _context.SaveChangesAsync();

        var apex1L = new ProductVariant
        {
            TenantId = tenant.Id,
            ProductId = prodApex.Id,
            VariantName = "1 Litre - White",
            SKU = "APX-WHT-1L",
            PrimaryBarcode = "8901234002012",
            UnitId = unitLtr.Id,
            TaxRateId = gst18.Id,
            Size = "1 Litre",
            Colour = "White",
            PurchasePrice = 410.00m,
            SellingPrice = 520.00m,
            MRP = 560.00m,
            WholesalePrice = 480.00m,
            ReorderLevel = 8.0m
        };

        var apex4L = new ProductVariant
        {
            TenantId = tenant.Id,
            ProductId = prodApex.Id,
            VariantName = "4 Litre - White",
            SKU = "APX-WHT-4L",
            PrimaryBarcode = null, // Optional barcode
            UnitId = unitLtr.Id,
            TaxRateId = gst18.Id,
            Size = "4 Litre",
            Colour = "White",
            PurchasePrice = 1550.00m,
            SellingPrice = 1950.00m,
            MRP = 2100.00m,
            WholesalePrice = 1800.00m,
            ReorderLevel = 4.0m
        };

        _context.ProductVariants.AddRange(apex1L, apex4L);
        await _context.SaveChangesAsync();
    }

    public async Task SeedTenantInitialStockAsync(Tenant tenant, Branch[] branches)
    {
        var variants = await _context.ProductVariants
            .Where(v => v.TenantId == tenant.Id && v.IsActive)
            .ToListAsync();

        foreach (var branch in branches)
        {
            foreach (var variant in variants)
            {
                var existingStock = await _context.BranchStocks
                    .FirstOrDefaultAsync(s => s.BranchId == branch.Id && s.ProductVariantId == variant.Id);

                if (existingStock == null)
                {
                    decimal initialQty = branch.IsMainBranch ? 50m : 25m;

                    var branchStock = new BranchStock
                    {
                        TenantId = tenant.Id,
                        CompanyId = branch.CompanyId,
                        BranchId = branch.Id,
                        ProductId = variant.ProductId,
                        ProductVariantId = variant.Id,
                        CurrentStock = initialQty,
                        AllocatedStock = 0m,
                        MinStockLevel = variant.ReorderLevel,
                        LastStockMovementAt = DateTime.UtcNow
                    };
                    _context.BranchStocks.Add(branchStock);

                    _context.StockTransactions.Add(new StockTransaction
                    {
                        TenantId = tenant.Id,
                        CompanyId = branch.CompanyId,
                        BranchId = branch.Id,
                        ProductId = variant.ProductId,
                        ProductVariantId = variant.Id,
                        TransactionType = StockTransactionType.OpeningStock,
                        QuantityBefore = 0m,
                        QuantityIn = initialQty,
                        QuantityOut = 0m,
                        BalanceAfter = initialQty,
                        QuantityAfter = initialQty,
                        SourceDocumentType = "OpeningStock",
                        SourceDocumentNumber = $"INITIAL-SETUP-{branch.BranchCode}",
                        ReferenceDocument = $"INITIAL-SETUP-{branch.BranchCode}",
                        TransactionDate = DateTime.UtcNow,
                        Reason = "Production Opening Stock Initialisation"
                    });
                }
            }
        }
        await _context.SaveChangesAsync();
        _logger.LogInformation("Opening stock initialized across all {Count} branches for {TenantName}.", branches.Length, tenant.Name);
    }

    public async Task SeedTenantSampleTransactionsAsync(Tenant tenant)
    {
        // Only seed if customers do not exist for this tenant
        if (await _context.Customers.AnyAsync(c => c.TenantId == tenant.Id))
        {
            return;
        }

        var branches = await _context.Branches.Where(b => b.TenantId == tenant.Id).ToListAsync();
        if (branches.Count == 0) return;

        var mainBranch = branches.FirstOrDefault(b => b.IsMainBranch) ?? branches[0];
        var counter = await _context.Counters.FirstOrDefaultAsync(c => c.TenantId == tenant.Id && c.BranchId == mainBranch.Id);
        var user = await _context.Users.FirstOrDefaultAsync(u => u.TenantId == tenant.Id);
        var variants = await _context.ProductVariants
            .Include(v => v.Product)
            .Include(v => v.TaxRate)
            .Include(v => v.Unit)
            .Where(v => v.TenantId == tenant.Id && v.IsActive)
            .ToListAsync();

        if (variants.Count == 0) return;

        // 1. Seed Sample Customers
        var walkInCustomer = new Customer
        {
            TenantId = tenant.Id,
            Code = "CUST-WALKIN",
            Name = "Walk-in Cash Customer",
            Phone = "9876500000",
            IsWalkIn = true,
            OutstandingBalance = 0m,
            CreditLimit = 0m
        };

        var contractorCustomer = new Customer
        {
            TenantId = tenant.Id,
            Code = "CUST-MUTHU",
            Name = "Muthu Paint Contractors",
            Phone = "9842112233",
            Email = "muthupaints@gmail.com",
            GSTIN = "33AAAPL1234A1Z5",
            Address = "15, South Car Street, Sankarankovil",
            City = "Sankarankovil",
            State = "Tamil Nadu",
            StateCode = "33",
            Pincode = "627756",
            CreditLimit = 50000.00m,
            OutstandingBalance = 6450.00m,
            IsWalkIn = false
        };

        var developerCustomer = new Customer
        {
            TenantId = tenant.Id,
            Code = "CUST-SHD",
            Name = "Tenkasi Housing Developers",
            Phone = "9842199887",
            GSTIN = "33BBBPM5678B1Z2",
            Address = "42, Tenkasi Road",
            City = "Tenkasi",
            State = "Tamil Nadu",
            StateCode = "33",
            CreditLimit = 150000.00m,
            OutstandingBalance = 18500.00m,
            IsWalkIn = false
        };

        _context.Customers.AddRange(walkInCustomer, contractorCustomer, developerCustomer);
        await _context.SaveChangesAsync();

        // 2. Seed Sample Suppliers
        var asianSupplier = new Supplier
        {
            TenantId = tenant.Id,
            Code = "SUP-ASIAN-MDU",
            Name = "Asian Paints Regional Depot",
            Phone = "0452-2554411",
            Email = "orders.madurai@asianpaints.com",
            GSTIN = "33AAACA1234F1Z8",
            Address = "Plot 14, SIDCO Industrial Estate",
            City = "Madurai",
            State = "Tamil Nadu",
            CreditPeriodDays = 30,
            CreditLimit = 500000.00m,
            OutstandingBalance = 48500.00m
        };

        var bergerSupplier = new Supplier
        {
            TenantId = tenant.Id,
            Code = "SUP-BERGER-TN",
            Name = "Berger Paints Regional Depot",
            Phone = "0462-2558899",
            Email = "sales.tirunelveli@bergerindia.com",
            GSTIN = "33AABCB5678G1Z6",
            Address = "3B, Bypass Road",
            City = "Tirunelveli",
            State = "Tamil Nadu",
            CreditPeriodDays = 21,
            CreditLimit = 300000.00m,
            OutstandingBalance = 15200.00m
        };

        _context.Suppliers.AddRange(asianSupplier, bergerSupplier);
        await _context.SaveChangesAsync();

        // 3. Seed Purchase Receipts (Inward Stock)
        var receipt1 = new PurchaseReceipt
        {
            TenantId = tenant.Id,
            BranchId = mainBranch.Id,
            SupplierId = asianSupplier.Id,
            ReceiptNumber = "PR-202611-001",
            SupplierInvoiceNumber = "AP-MDU-99812",
            ReceiptDate = DateTime.UtcNow.AddDays(-5),
            Status = PurchaseReceiptStatus.Received,
            SubTotal = 45000.00m,
            TaxAmount = 8100.00m,
            TotalAmount = 53100.00m,
            Notes = "Weekly replenishment of Interior & Exterior emulsion stock"
        };
        _context.PurchaseReceipts.Add(receipt1);

        var receipt2 = new PurchaseReceipt
        {
            TenantId = tenant.Id,
            BranchId = mainBranch.Id,
            SupplierId = asianSupplier.Id,
            ReceiptNumber = "PR-202611-002",
            SupplierInvoiceNumber = "AP-MDU-99885",
            ReceiptDate = DateTime.UtcNow.AddDays(-1),
            Status = PurchaseReceiptStatus.Received,
            SubTotal = 28000.00m,
            TaxAmount = 5040.00m,
            TotalAmount = 33040.00m,
            Notes = "Emergency restocking of 10L Brilliant White"
        };
        _context.PurchaseReceipts.Add(receipt2);
        await _context.SaveChangesAsync();

        // 4. Sales Invoices seeding disabled to allow clean live transaction testing per branch
        _logger.LogInformation("Successfully seeded sample purchase receipts, suppliers, and customers for {TenantName}. Sales transactions left clean for live testing.", tenant.Name);
    }

    public async Task SeedExtendedMultiBranchDataAsync(Tenant tenant)
    {
        var branches = await _context.Branches.Where(b => b.TenantId == tenant.Id).OrderBy(b => b.BranchCode).ToListAsync();
        if (branches.Count < 3) return;

        var mainBranch = branches.FirstOrDefault(b => b.BranchCode == "TSTP-SKL" || b.BranchCode == "BR-SKL-01") ?? branches[0];
        var branch2 = branches.FirstOrDefault(b => b.BranchCode == "TSTP-VLG" || b.BranchCode == "BR-SKL-02") ?? branches[1];
        var branch3 = branches.FirstOrDefault(b => b.BranchCode == "UT-MDU" || b.BranchCode == "BR-SRD-01") ?? branches[2];

        var cashierRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Cashier");
        if (cashierRole == null) return;

        // 1. Ensure 3 Dedicated Branch Cashiers
        var branchCashiers = new[]
        {
            (Username: "cashier_main", Email: "cashier.main@tharunpaints.com", Name: "Sankarankovil Main Cashier", Password: "Main@123", Branch: mainBranch),
            (Username: "cashier_tenkasi", Email: "cashier.tenkasi@tharunpaints.com", Name: "Tenkasi Road Branch Cashier", Password: "Tenkasi@123", Branch: branch2),
            (Username: "cashier_surandai", Email: "cashier.surandai@tharunpaints.com", Name: "Surandai Depot Cashier", Password: "Surandai@123", Branch: branch3)
        };

        foreach (var bc in branchCashiers)
        {
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.Username == bc.Username);
            if (existingUser == null)
            {
                var newUser = new User
                {
                    TenantId = tenant.Id,
                    Username = bc.Username,
                    Email = bc.Email,
                    FullName = bc.Name,
                    PasswordHash = _passwordHasher.HashPassword(bc.Password),
                    IsSuperAdmin = false,
                    IsActive = true
                };
                _context.Users.Add(newUser);
                await _context.SaveChangesAsync();

                _context.UserRoles.Add(new UserRole
                {
                    UserId = newUser.Id,
                    RoleId = cashierRole.Id
                });

                _context.UserBranchAccesses.Add(new UserBranchAccess
                {
                    UserId = newUser.Id,
                    BranchId = bc.Branch.Id,
                    IsDefault = true
                });
                await _context.SaveChangesAsync();
            }
        }

        // 2. Ensure Electrical and Plumbing Catalogue
        var gst18 = await _context.TaxRates.FirstOrDefaultAsync(t => t.TenantId == tenant.Id && t.RatePercentage == 18.0m);
        var unitPc = await _context.Units.FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.Code == "PCS")
            ?? new Unit { TenantId = tenant.Id, Name = "Piece", Code = "PCS", Symbol = "pc", AllowDecimals = false };
        var unitMtr = await _context.Units.FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.Code == "MTR");
        if (unitMtr == null)
        {
            unitMtr = new Unit { TenantId = tenant.Id, Name = "Metre", Code = "MTR", Symbol = "m", AllowDecimals = true, DecimalPlaces = 2 };
            _context.Units.Add(unitMtr);
            await _context.SaveChangesAsync();
        }

        var catElec = await _context.Categories.FirstOrDefaultAsync(c => c.TenantId == tenant.Id && c.Code == "CAT-ELEC");
        if (catElec == null)
        {
            catElec = new Category { TenantId = tenant.Id, Name = "Electricals & Cables", Code = "CAT-ELEC", Description = "Wires, Switches, Lighting & MCB" };
            _context.Categories.Add(catElec);
        }

        var catPlumb = await _context.Categories.FirstOrDefaultAsync(c => c.TenantId == tenant.Id && c.Code == "CAT-PLUMB");
        if (catPlumb == null)
        {
            catPlumb = new Category { TenantId = tenant.Id, Name = "Plumbing & Sanitaryware", Code = "CAT-PLUMB", Description = "CPVC/PVC Pipes, Fittings, Taps & Solvents" };
            _context.Categories.Add(catPlumb);
        }
        await _context.SaveChangesAsync();

        // Brands
        var brandFinolex = await _context.Brands.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.Code == "FINOLEX");
        if (brandFinolex == null)
        {
            brandFinolex = new Brand { TenantId = tenant.Id, Name = "Finolex Cables", Code = "FINOLEX", Description = "Electrical Wires & Cables" };
            _context.Brands.Add(brandFinolex);
        }
        var brandAnchor = await _context.Brands.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.Code == "ANCHOR");
        if (brandAnchor == null)
        {
            brandAnchor = new Brand { TenantId = tenant.Id, Name = "Anchor Panasonic", Code = "ANCHOR", Description = "Modular Switches & Sockets" };
            _context.Brands.Add(brandAnchor);
        }
        var brandPhilips = await _context.Brands.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.Code == "PHILIPS");
        if (brandPhilips == null)
        {
            brandPhilips = new Brand { TenantId = tenant.Id, Name = "Philips Lighting", Code = "PHILIPS", Description = "LED Bulbs, Battens & Luminaires" };
            _context.Brands.Add(brandPhilips);
        }
        var brandHavells = await _context.Brands.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.Code == "HAVELLS");
        if (brandHavells == null)
        {
            brandHavells = new Brand { TenantId = tenant.Id, Name = "Havells India", Code = "HAVELLS", Description = "Switchgear & Circuit Breakers" };
            _context.Brands.Add(brandHavells);
        }
        var brandAshirvad = await _context.Brands.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.Code == "ASHIRVAD");
        if (brandAshirvad == null)
        {
            brandAshirvad = new Brand { TenantId = tenant.Id, Name = "Ashirvad Pipes", Code = "ASHIRVAD", Description = "CPVC & PVC Plumbing Systems" };
            _context.Brands.Add(brandAshirvad);
        }
        var brandWatertec = await _context.Brands.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.Code == "WATERTEC");
        if (brandWatertec == null)
        {
            brandWatertec = new Brand { TenantId = tenant.Id, Name = "Watertec Sanitaryware", Code = "WATERTEC", Description = "Polymer & Brass Bathroom Taps" };
            _context.Brands.Add(brandWatertec);
        }
        await _context.SaveChangesAsync();

        // Products & Variants Check
        if (!await _context.Products.AnyAsync(p => p.TenantId == tenant.Id && p.Code == "PRD-FIN-15"))
        {
            // 1. Finolex 1.5 sq mm Wire
            var prodFin15 = new Product
            {
                TenantId = tenant.Id,
                CategoryId = catElec.Id,
                BrandId = brandFinolex.Id,
                Name = "Finolex 1.5 sq mm FR House Wire",
                Code = "PRD-FIN-15",
                HsnCode = "8544",
                Description = "100% Electrolytic Grade Copper flame retardant wire"
            };
            _context.Products.Add(prodFin15);
            await _context.SaveChangesAsync();

            var vFinRed = new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodFin15.Id,
                VariantName = "90 Metre Coil - Red",
                SKU = "FIN-15R-90M",
                PrimaryBarcode = "8901234101018",
                UnitId = unitMtr.Id,
                TaxRateId = gst18?.Id,
                Size = "90m",
                Colour = "Red",
                PurchasePrice = 1420.00m,
                SellingPrice = 1750.00m,
                MRP = 1950.00m,
                WholesalePrice = 1620.00m,
                ReorderLevel = 10.0m
            };
            var vFinBlk = new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodFin15.Id,
                VariantName = "90 Metre Coil - Black",
                SKU = "FIN-15B-90M",
                PrimaryBarcode = "8901234101025",
                UnitId = unitMtr.Id,
                TaxRateId = gst18?.Id,
                Size = "90m",
                Colour = "Black",
                PurchasePrice = 1420.00m,
                SellingPrice = 1750.00m,
                MRP = 1950.00m,
                WholesalePrice = 1620.00m,
                ReorderLevel = 8.0m
            };
            _context.ProductVariants.AddRange(vFinRed, vFinBlk);
            await _context.SaveChangesAsync();

            // 2. Anchor Roma Switch
            var prodAnchor = new Product
            {
                TenantId = tenant.Id,
                CategoryId = catElec.Id,
                BrandId = brandAnchor.Id,
                Name = "Anchor Roma Modular Switch 6A",
                Code = "PRD-ANC-ROMA",
                HsnCode = "8536",
                Description = "Classic white 1-way smooth rocker switch"
            };
            _context.Products.Add(prodAnchor);
            await _context.SaveChangesAsync();

            var vAnchor6A = new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodAnchor.Id,
                VariantName = "6A 1-Way Switch",
                SKU = "ANC-ROMA-6A",
                PrimaryBarcode = "8901234103012",
                UnitId = unitPc.Id,
                TaxRateId = gst18?.Id,
                Size = "Standard",
                Colour = "White",
                PurchasePrice = 32.00m,
                SellingPrice = 48.00m,
                MRP = 62.00m,
                ReorderLevel = 25.0m
            };
            _context.ProductVariants.Add(vAnchor6A);

            // 3. Philips 9W LED Lamp
            var prodPhilips = new Product
            {
                TenantId = tenant.Id,
                CategoryId = catElec.Id,
                BrandId = brandPhilips.Id,
                Name = "Philips Stellar Bright 9W LED Lamp",
                Code = "PRD-PHL-LED",
                HsnCode = "8539",
                Description = "Energy efficient cool daylight B22 bulb"
            };
            _context.Products.Add(prodPhilips);
            await _context.SaveChangesAsync();

            var vPhil9W = new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodPhilips.Id,
                VariantName = "9W Cool Daylight (B22)",
                SKU = "PHL-LED-9W",
                PrimaryBarcode = "8901234104019",
                UnitId = unitPc.Id,
                TaxRateId = gst18?.Id,
                Size = "9W",
                Colour = "Cool Daylight",
                PurchasePrice = 75.00m,
                SellingPrice = 110.00m,
                MRP = 149.00m,
                ReorderLevel = 12.0m
            };
            _context.ProductVariants.Add(vPhil9W);

            // 4. Havells 16A MCB
            var prodHavells = new Product
            {
                TenantId = tenant.Id,
                CategoryId = catElec.Id,
                BrandId = brandHavells.Id,
                Name = "Havells Euro-X Single Pole MCB 16A",
                Code = "PRD-HVL-MCB",
                HsnCode = "8536",
                Description = "C-Curve 10kA short circuit capacity MCB"
            };
            _context.Products.Add(prodHavells);
            await _context.SaveChangesAsync();

            var vHav16A = new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodHavells.Id,
                VariantName = "16A SP C-Curve",
                SKU = "HVL-MCB-16A",
                PrimaryBarcode = "8901234105016",
                UnitId = unitPc.Id,
                TaxRateId = gst18?.Id,
                Size = "16A",
                PurchasePrice = 145.00m,
                SellingPrice = 215.00m,
                MRP = 280.00m,
                ReorderLevel = 6.0m
            };
            _context.ProductVariants.Add(vHav16A);

            // 5. Ashirvad CPVC Pipe 1 Inch
            var prodAshirvad = new Product
            {
                TenantId = tenant.Id,
                CategoryId = catPlumb.Id,
                BrandId = brandAshirvad.Id,
                Name = "Ashirvad FlowGuard Plus CPVC Pipe",
                Code = "PRD-ASH-CPVC",
                HsnCode = "3917",
                Description = "Hot & cold potable water distribution pipe"
            };
            _context.Products.Add(prodAshirvad);
            await _context.SaveChangesAsync();

            var vAsh1In = new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodAshirvad.Id,
                VariantName = "1 Inch (25mm) - 3 Metre SDR 11",
                SKU = "ASH-CPVC-1IN",
                PrimaryBarcode = "8901234201015",
                UnitId = unitPc.Id,
                TaxRateId = gst18?.Id,
                Size = "1 Inch 3m",
                PurchasePrice = 340.00m,
                SellingPrice = 460.00m,
                MRP = 540.00m,
                ReorderLevel = 10.0m
            };
            var vAshElbow = new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodAshirvad.Id,
                VariantName = "1 Inch CPVC 90 Degree Elbow",
                SKU = "ASH-ELB-1IN",
                PrimaryBarcode = "8901234202012",
                UnitId = unitPc.Id,
                TaxRateId = gst18?.Id,
                Size = "1 Inch",
                PurchasePrice = 24.00m,
                SellingPrice = 38.00m,
                MRP = 48.00m,
                ReorderLevel = 15.0m
            };
            _context.ProductVariants.AddRange(vAsh1In, vAshElbow);

            // 6. Watertec Bib Cock
            var prodWatertec = new Product
            {
                TenantId = tenant.Id,
                CategoryId = catPlumb.Id,
                BrandId = brandWatertec.Id,
                Name = "Watertec Deluxe Engineering Polymer Bib Cock",
                Code = "PRD-WTC-TAP",
                HsnCode = "8481",
                Description = "Drip-free ceramic disc polymer tap with wall flange"
            };
            _context.Products.Add(prodWatertec);
            await _context.SaveChangesAsync();

            var vWtcBib = new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodWatertec.Id,
                VariantName = "Bib Cock with Wall Flange - White",
                SKU = "WTC-BIB-WHT",
                PrimaryBarcode = "8901234204016",
                UnitId = unitPc.Id,
                TaxRateId = gst18?.Id,
                Size = "1/2 Inch",
                Colour = "White",
                PurchasePrice = 110.00m,
                SellingPrice = 165.00m,
                MRP = 210.00m,
                ReorderLevel = 8.0m
            };
            _context.ProductVariants.Add(vWtcBib);
            await _context.SaveChangesAsync();
        }

        // 2b. Clean up legacy Supermarket / Grocery seed items (if previously seeded) & ensure Construction Chemicals catalogue
        var legacyGroceryCatCodes = new[] { "CAT-FMCG", "CAT-STAPLE", "CAT-DAIRY", "CAT-CLEAN" };
        var legacyGroceryBrandCodes = new[] { "TATA", "ITC", "NESTLE", "AMUL", "HUL" };
        var legacyGroceryProdCodes = new[] { "PRD-TAT-SALT", "PRD-ITC-ATTA", "PRD-NES-MAGGI", "PRD-AML-BTR", "PRD-HUL-SURF" };

        var legacyProducts = await _context.Products
            .IgnoreQueryFilters()
            .Where(p => p.TenantId == tenant.Id &&
                (legacyGroceryProdCodes.Contains(p.Code) ||
                 (p.Category != null && legacyGroceryCatCodes.Contains(p.Category.Code))))
            .ToListAsync();

        if (legacyProducts.Count > 0)
        {
            var legacyProdIds = legacyProducts.Select(p => p.Id).ToList();
            var legacyVariants = await _context.ProductVariants
                .IgnoreQueryFilters()
                .Where(v => v.TenantId == tenant.Id && legacyProdIds.Contains(v.ProductId))
                .ToListAsync();

            var legacyVariantIds = legacyVariants.Select(v => v.Id).ToList();
            if (legacyVariantIds.Count > 0)
            {
                var legacyStocks = await _context.BranchStocks
                    .Where(bs => legacyVariantIds.Contains(bs.ProductVariantId))
                    .ToListAsync();
                if (legacyStocks.Count > 0)
                    _context.BranchStocks.RemoveRange(legacyStocks);
            }

            foreach (var v in legacyVariants)
            {
                v.IsActive = false;
                v.IsDeleted = true;
            }
            foreach (var p in legacyProducts)
            {
                p.IsActive = false;
                p.IsDeleted = true;
            }
            await _context.SaveChangesAsync();
        }

        var legacyCats = await _context.Categories
            .IgnoreQueryFilters()
            .Where(c => c.TenantId == tenant.Id && legacyGroceryCatCodes.Contains(c.Code))
            .ToListAsync();
        foreach (var c in legacyCats)
        {
            c.IsActive = false;
            c.IsDeleted = true;
        }

        var legacyBrands = await _context.Brands
            .IgnoreQueryFilters()
            .Where(b => b.TenantId == tenant.Id && legacyGroceryBrandCodes.Contains(b.Code))
            .ToListAsync();
        foreach (var b in legacyBrands)
        {
            b.IsActive = false;
            b.IsDeleted = true;
        }
        if (legacyCats.Count > 0 || legacyBrands.Count > 0)
            await _context.SaveChangesAsync();

        var unitKg = await _context.Units.FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.Code == "KGS") ?? unitPc;
        var unitLtr = await _context.Units.FirstOrDefaultAsync(u => u.TenantId == tenant.Id && (u.Code == "LTR" || u.Symbol == "L")) ?? unitPc;

        var catChem = await _context.Categories.FirstOrDefaultAsync(c => c.TenantId == tenant.Id && c.Code == "CAT-CHEM");
        if (catChem == null)
        {
            catChem = new Category
            {
                TenantId = tenant.Id,
                Name = "Construction Chemicals & Adhesives",
                Code = "CAT-CHEM",
                Description = "Tile Adhesives, Epoxy Grout, Waterproofing Compounds & Thinners"
            };
            _context.Categories.Add(catChem);
            await _context.SaveChangesAsync();
        }

        var brandMyk = await _context.Brands.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.Code == "MYK");
        if (brandMyk == null)
        {
            brandMyk = new Brand { TenantId = tenant.Id, Name = "MYK Arment / Laticrete", Code = "MYK", Description = "Tile Adhesives, Grouts & Construction Chemicals" };
            _context.Brands.Add(brandMyk);
        }
        var brandBostik = await _context.Brands.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.Code == "BOSTIK");
        if (brandBostik == null)
        {
            brandBostik = new Brand { TenantId = tenant.Id, Name = "Bostik India", Code = "BOSTIK", Description = "Epoxy Grouts, Sealants & Waterproofing" };
            _context.Brands.Add(brandBostik);
        }
        var brandDrFixit = await _context.Brands.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.Code == "DRFIXIT");
        if (brandDrFixit == null)
        {
            brandDrFixit = new Brand { TenantId = tenant.Id, Name = "Dr. Fixit / Pidilite", Code = "DRFIXIT", Description = "Waterproofing & Concrete Admixtures" };
            _context.Brands.Add(brandDrFixit);
        }
        await _context.SaveChangesAsync();

        if (!await _context.Products.AnyAsync(p => p.TenantId == tenant.Id && p.Code == "PRD-MYK-ADH"))
        {
            var prodAdhesive = new Product
            {
                TenantId = tenant.Id,
                CategoryId = catChem.Id,
                BrandId = brandMyk.Id,
                Name = "MYK Laticrete 315 Polymer Tile Adhesive (Grey)",
                Code = "PRD-MYK-ADH",
                HsnCode = "3824",
                Description = "High-strength polymer-modified grey cementitious tile adhesive"
            };
            _context.Products.Add(prodAdhesive);
            await _context.SaveChangesAsync();

            _context.ProductVariants.Add(new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodAdhesive.Id,
                VariantName = "20 kg Bag",
                SKU = "MYK-ADH-20KG",
                PrimaryBarcode = "8906001315201",
                UnitId = unitKg.Id,
                TaxRateId = gst18?.Id,
                Size = "20 kg",
                PurchasePrice = 440.00m,
                SellingPrice = 540.00m,
                MRP = 620.00m,
                ReorderLevel = 10.0m
            });

            var prodEpoxy = new Product
            {
                TenantId = tenant.Id,
                CategoryId = catChem.Id,
                BrandId = brandBostik.Id,
                Name = "Bostik Two-Component Epoxy Tile Grout",
                Code = "PRD-BST-EPX",
                HsnCode = "3214",
                Description = "Stain-free chemical-resistant epoxy tile joint filler"
            };
            _context.Products.Add(prodEpoxy);
            await _context.SaveChangesAsync();

            _context.ProductVariants.AddRange(
                new ProductVariant
                {
                    TenantId = tenant.Id,
                    ProductId = prodEpoxy.Id,
                    VariantName = "1 kg Combo Pack",
                    SKU = "BST-EPX-1KG",
                    PrimaryBarcode = "8906002010014",
                    UnitId = unitKg.Id,
                    TaxRateId = gst18?.Id,
                    Size = "1 kg",
                    PurchasePrice = 690.00m,
                    SellingPrice = 840.00m,
                    MRP = 950.00m,
                    ReorderLevel = 8.0m
                },
                new ProductVariant
                {
                    TenantId = tenant.Id,
                    ProductId = prodEpoxy.Id,
                    VariantName = "5 kg Contractor Pack",
                    SKU = "BST-EPX-5KG",
                    PrimaryBarcode = "8906002050058",
                    UnitId = unitKg.Id,
                    TaxRateId = gst18?.Id,
                    Size = "5 kg",
                    PurchasePrice = 3150.00m,
                    SellingPrice = 3750.00m,
                    MRP = 4200.00m,
                    ReorderLevel = 4.0m
                }
            );

            var prodWpf = new Product
            {
                TenantId = tenant.Id,
                CategoryId = catChem.Id,
                BrandId = brandDrFixit.Id,
                Name = "Dr. Fixit Pidiproof LW+ Waterproofing Compound",
                Code = "PRD-DRF-WPF",
                HsnCode = "3824",
                Description = "Integral liquid waterproofing admixture for plaster & concrete"
            };
            _context.Products.Add(prodWpf);
            await _context.SaveChangesAsync();

            _context.ProductVariants.Add(new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodWpf.Id,
                VariantName = "5 Litre Can",
                SKU = "DRF-LW-5L",
                PrimaryBarcode = "8901860050112",
                UnitId = unitLtr.Id,
                TaxRateId = gst18?.Id,
                Size = "5 Litre",
                PurchasePrice = 680.00m,
                SellingPrice = 820.00m,
                MRP = 925.00m,
                ReorderLevel = 8.0m
            });

            var prodThinner = new Product
            {
                TenantId = tenant.Id,
                CategoryId = catChem.Id,
                BrandId = brandDrFixit.Id,
                Name = "NC & PU Wood Finish Thinner",
                Code = "PRD-THN-NC",
                HsnCode = "3814",
                Description = "Fast-drying lacquer & wood coating solvent thinner"
            };
            _context.Products.Add(prodThinner);
            await _context.SaveChangesAsync();

            _context.ProductVariants.Add(new ProductVariant
            {
                TenantId = tenant.Id,
                ProductId = prodThinner.Id,
                VariantName = "5 Litre Tin",
                SKU = "THN-NC-5L",
                PrimaryBarcode = "8906003050011",
                UnitId = unitLtr.Id,
                TaxRateId = gst18?.Id,
                Size = "5 Litre",
                PurchasePrice = 490.00m,
                SellingPrice = 610.00m,
                MRP = 690.00m,
                ReorderLevel = 8.0m
            });

            await _context.SaveChangesAsync();
        }

        // 3. Ensure Multi-Branch Stock Initialization & Configure Low/Out of Stock Items
        var allVariants = await _context.ProductVariants.Where(v => v.TenantId == tenant.Id && v.IsActive).ToListAsync();
        var activeBranches = branches.Where(b => b.IsActive).ToList();
        var existingStockKeys = (await _context.BranchStocks
            .Where(s => s.TenantId == tenant.Id)
            .Select(s => new { s.BranchId, s.ProductVariantId })
            .ToListAsync())
            .Select(x => (x.BranchId, x.ProductVariantId))
            .ToHashSet();

        foreach (var br in activeBranches)
        {
            foreach (var variant in allVariants)
            {
                if (!existingStockKeys.Contains((br.Id, variant.Id)))
                {
                    decimal stockQty = br.IsMainBranch ? 40m : 20m;

                    // Intentionally set Out-of-Stock and Low-Stock triggers
                    if ((br.BranchCode == "TSTP-SKL" || br.BranchCode == "BR-SKL-01") && variant.SKU == "ASH-ELB-1IN")
                    {
                        stockQty = 0m; // OUT OF STOCK
                    }
                    else if ((br.BranchCode == "TSTP-SKL" || br.BranchCode == "BR-SKL-01") && variant.SKU == "PHL-LED-9W")
                    {
                        stockQty = 3m; // LOW STOCK (Reorder level is 12)
                    }
                    else if ((br.BranchCode == "TSTP-VLG" || br.BranchCode == "BR-SKL-02") && variant.SKU == "HVL-MCB-16A")
                    {
                        stockQty = 0m; // OUT OF STOCK
                    }
                    else if ((br.BranchCode == "TSTP-VLG" || br.BranchCode == "BR-SKL-02") && variant.SKU == "WTC-BIB-WHT")
                    {
                        stockQty = 2m; // LOW STOCK (Reorder level is 8)
                    }
                    else if ((br.BranchCode == "UT-MDU" || br.BranchCode == "BR-SRD-01") && variant.SKU == "FIN-15R-90M")
                    {
                        stockQty = 2m; // LOW STOCK
                    }

                    _context.BranchStocks.Add(new BranchStock
                    {
                        TenantId = tenant.Id,
                        BranchId = br.Id,
                        ProductVariantId = variant.Id,
                        CurrentStock = stockQty,
                        AllocatedStock = 0m,
                        MinStockLevel = variant.ReorderLevel,
                        LastStockMovementAt = DateTime.UtcNow
                    });

                    _context.StockTransactions.Add(new StockTransaction
                    {
                        TenantId = tenant.Id,
                        BranchId = br.Id,
                        ProductVariantId = variant.Id,
                        TransactionType = StockTransactionType.OpeningStock,
                        QuantityIn = stockQty,
                        QuantityOut = 0m,
                        BalanceAfter = stockQty,
                        ReferenceDocument = $"INITIAL-EXT-{br.BranchCode}",
                        TransactionDate = DateTime.UtcNow,
                        Reason = "Extended Branch Opening Stock Initialisation"
                    });
                }
            }
        }
        await _context.SaveChangesAsync();

        // 4. Sales transactions left completely empty so users can record real branch-specific bills
        await _context.SaveChangesAsync();
        _logger.LogInformation("Extended catalogue, dedicated cashiers, and branch inventory successfully seeded for {TenantName}. Sales ledger is clean for user testing.", tenant.Name);
    }

    public async Task SeedMultiCompanyAndFiveBranchesAsync(Tenant tenant)
    {
        // 1. Company 1: T.S. Tharun Paints (GSTIN: 33EXLPS0720R2ZV)
        var tharunCompany = await _context.Companies.FirstOrDefaultAsync(c =>
            c.TenantId == tenant.Id && (c.TradeName == "TS Tharun Paints" || c.TradeName == "T.S. Tharun Paints" || c.LegalName == "T.S. Tharun Paints" || c.GSTIN == "33EXLPS0720R2ZV" || c.GSTIN == "33AAAAA0000A1Z5"));

        if (tharunCompany == null)
        {
            tharunCompany = new Company
            {
                TenantId = tenant.Id,
                LegalName = "T.S. Tharun Paints",
                TradeName = "T.S. Tharun Paints",
                GSTIN = "33EXLPS0720R2ZV",
                AddressLine1 = "DOOR NO-695, THIRUVENKADAM ROAD, NEAR NEW BUS STAND",
                City = "Sankarankoil, Tenkasi",
                State = "Tamil Nadu",
                StateCode = "33",
                Pincode = "627756",
                Phone = "97505 07565",
                Email = "t.s.tharunpaints@gmail.com",
                Currency = "INR",
                CurrencySymbol = "₹"
            };
            _context.Companies.Add(tharunCompany);
        }
        else
        {
            tharunCompany.LegalName = "T.S. Tharun Paints";
            tharunCompany.TradeName = "T.S. Tharun Paints";
            tharunCompany.GSTIN = "33EXLPS0720R2ZV";
            tharunCompany.AddressLine1 = "DOOR NO-695, THIRUVENKADAM ROAD, NEAR NEW BUS STAND";
            tharunCompany.City = "Sankarankoil, Tenkasi";
            tharunCompany.State = "Tamil Nadu";
            tharunCompany.StateCode = "33";
            tharunCompany.Pincode = "627756";
            tharunCompany.Phone = "97505 07565";
            tharunCompany.Email = "t.s.tharunpaints@gmail.com";
        }
        await _context.SaveChangesAsync();

        // 2. Company 2: UniTech Construction Chemicals (GSTIN: 33EXLPS0720R1ZW)
        var unitechCompany = await _context.Companies.FirstOrDefaultAsync(c =>
            c.TenantId == tenant.Id && (c.TradeName == "UniTech Construction Chemicals" || c.LegalName == "UniTech Construction Chemicals" || c.GSTIN == "33EXLPS0720R1ZW"));

        if (unitechCompany == null)
        {
            unitechCompany = new Company
            {
                TenantId = tenant.Id,
                LegalName = "UniTech Construction Chemicals",
                TradeName = "UniTech Construction Chemicals",
                GSTIN = "33EXLPS0720R1ZW",
                AddressLine1 = "Plot No. 84, 2/617, Maahin Manzil Ablock Ground Floor, Silapathikara 1st Street, Senthamizh Nagar, Karuppayurani",
                City = "Madurai",
                State = "Tamil Nadu",
                StateCode = "33",
                Pincode = "625020",
                Phone = "9487857565",
                Email = "unitechmdu2013@gmail.com",
                Currency = "INR",
                CurrencySymbol = "₹"
            };
            _context.Companies.Add(unitechCompany);
        }
        else
        {
            unitechCompany.LegalName = "UniTech Construction Chemicals";
            unitechCompany.TradeName = "UniTech Construction Chemicals";
            unitechCompany.GSTIN = "33EXLPS0720R1ZW";
            unitechCompany.AddressLine1 = "Plot No. 84, 2/617, Maahin Manzil Ablock Ground Floor, Silapathikara 1st Street, Senthamizh Nagar, Karuppayurani";
            unitechCompany.City = "Madurai";
            unitechCompany.State = "Tamil Nadu";
            unitechCompany.StateCode = "33";
            unitechCompany.Pincode = "625020";
            unitechCompany.Phone = "9487857565";
            unitechCompany.Email = "unitechmdu2013@gmail.com";
        }
        await _context.SaveChangesAsync();

        // Reconcile historical SellerGstin snapshots on existing Sales & Estimates if swapped earlier
        var swappedTharunSales = await _context.Sales
            .Where(s => s.TenantId == tenant.Id && s.CompanyId == tharunCompany.Id && s.SellerGstin == "33EXLPS0720R1ZW")
            .ToListAsync();
        foreach (var sale in swappedTharunSales) sale.SellerGstin = "33EXLPS0720R2ZV";

        var swappedUnitechSales = await _context.Sales
            .Where(s => s.TenantId == tenant.Id && s.CompanyId == unitechCompany.Id && s.SellerGstin == "33EXLPS0720R2ZV")
            .ToListAsync();
        foreach (var sale in swappedUnitechSales) sale.SellerGstin = "33EXLPS0720R1ZW";

        var swappedTharunEst = await _context.Estimates
            .Where(e => e.TenantId == tenant.Id && e.CompanyId == tharunCompany.Id && e.SellerGstin == "33EXLPS0720R1ZW")
            .ToListAsync();
        foreach (var est in swappedTharunEst) est.SellerGstin = "33EXLPS0720R2ZV";

        var swappedUnitechEst = await _context.Estimates
            .Where(e => e.TenantId == tenant.Id && e.CompanyId == unitechCompany.Id && e.SellerGstin == "33EXLPS0720R2ZV")
            .ToListAsync();
        foreach (var est in swappedUnitechEst) est.SellerGstin = "33EXLPS0720R1ZW";

        if (swappedTharunSales.Count > 0 || swappedUnitechSales.Count > 0 || swappedTharunEst.Count > 0 || swappedUnitechEst.Count > 0)
        {
            await _context.SaveChangesAsync();
        }

        // Update default TenantTaxSetting if still pointing to placeholder or old swapped GSTIN
        var taxSetting = await _context.TenantTaxSettings.FirstOrDefaultAsync(t => t.TenantId == tenant.Id);
        if (taxSetting != null && (string.IsNullOrEmpty(taxSetting.GSTIN) || taxSetting.GSTIN == "33AAAAA0000A1Z5" || taxSetting.GSTIN == "33EXLPS0720R1ZW"))
        {
            taxSetting.GSTIN = "33EXLPS0720R2ZV";
            taxSetting.LegalBusinessName = "T.S. Tharun Paints";
            taxSetting.TradeName = "T.S. Tharun Paints";
            await _context.SaveChangesAsync();
        }

        // 3. Branches (5 Confirmed Branches across 2 Companies)
        // Branch 1: T.S. Tharun Paints - Sankarankovil
        var tstpSkl = await _context.Branches.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && (b.BranchCode == "TSTP-SKL" || b.BranchCode == "BR-SKL-01"));
        if (tstpSkl == null)
        {
            tstpSkl = new Branch { TenantId = tenant.Id, BranchCode = "TSTP-SKL" };
            _context.Branches.Add(tstpSkl);
        }
        tstpSkl.CompanyId = tharunCompany.Id;
        tstpSkl.BranchCode = "TSTP-SKL";
        tstpSkl.Name = "T.S. Tharun Paints – Sankarankovil";
        tstpSkl.IsMainBranch = true;
        tstpSkl.IsActive = true;
        tstpSkl.AddressLine1 = "DOOR NO-695, THIRUVENKADAM ROAD, NEAR NEW BUS STAND";
        tstpSkl.City = "Sankarankoil, Tenkasi";
        tstpSkl.State = "Tamil Nadu";
        tstpSkl.StateCode = "33";
        tstpSkl.Pincode = "627756";
        tstpSkl.Phone = "97505 07565";
        tstpSkl.Email = "t.s.tharunpaints@gmail.com";
        tstpSkl.InvoicePrefix = "TSTP-SKL";

        // Branch 2: T.S. Tharun Paints - Vennilingapuram
        var tstpVlg = await _context.Branches.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && (b.BranchCode == "TSTP-VLG" || b.BranchCode == "BR-SKL-02"));
        if (tstpVlg == null)
        {
            tstpVlg = new Branch { TenantId = tenant.Id, BranchCode = "TSTP-VLG" };
            _context.Branches.Add(tstpVlg);
        }
        tstpVlg.CompanyId = tharunCompany.Id;
        tstpVlg.BranchCode = "TSTP-VLG";
        tstpVlg.Name = "T.S. Tharun Paints – Vennilingapuram";
        tstpVlg.IsMainBranch = false;
        tstpVlg.IsActive = true;
        tstpVlg.AddressLine1 = "43/2, Nethaji Street";
        tstpVlg.City = "Vennilingapuram";
        tstpVlg.State = "Tamil Nadu";
        tstpVlg.StateCode = "33";
        tstpVlg.Pincode = "627865";
        tstpVlg.Phone = "04636 290565";
        tstpVlg.Email = "t.s.tharunpaints@gmail.com";
        tstpVlg.InvoicePrefix = "TSTP-VLG";

        // Branch 3: UniTech - Madurai Head Office
        var utMdu = await _context.Branches.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.BranchCode == "UT-MDU");
        if (utMdu == null)
        {
            utMdu = new Branch { TenantId = tenant.Id, BranchCode = "UT-MDU" };
            _context.Branches.Add(utMdu);
        }
        utMdu.CompanyId = unitechCompany.Id;
        utMdu.BranchCode = "UT-MDU";
        utMdu.Name = "UniTech – Madurai Head Office";
        utMdu.IsMainBranch = true;
        utMdu.IsActive = true;
        utMdu.AddressLine1 = "Plot No. 84, 2/617, Maahin Manzil Ablock Ground Floor, Silapathikara 1st Street, Senthamizh Nagar, Karuppayurani";
        utMdu.City = "Madurai";
        utMdu.State = "Tamil Nadu";
        utMdu.StateCode = "33";
        utMdu.Pincode = "625020";
        utMdu.Phone = "9487857565";
        utMdu.Email = "unitechmdu2013@gmail.com";
        utMdu.InvoicePrefix = "UT-MDU";

        // Branch 4: UniTech - Tirunelveli
        var utTnv = await _context.Branches.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.BranchCode == "UT-TNV");
        if (utTnv == null)
        {
            utTnv = new Branch { TenantId = tenant.Id, BranchCode = "UT-TNV" };
            _context.Branches.Add(utTnv);
        }
        utTnv.CompanyId = unitechCompany.Id;
        utTnv.BranchCode = "UT-TNV";
        utTnv.Name = "UniTech – Tirunelveli";
        utTnv.IsMainBranch = false;
        utTnv.IsActive = true;
        utTnv.AddressLine1 = "ANBU NAGAR ,SWIMMING FOOL STREET, PERUMALPURAM";
        utTnv.City = "TIRUNELVELI";
        utTnv.State = "Tamil Nadu";
        utTnv.StateCode = "33";
        utTnv.Pincode = "627007";
        utTnv.Phone = "9487857565";
        utTnv.Email = "unitechmdu2013@gmail.com";
        utTnv.InvoicePrefix = "UT-TNV";

        // Branch 5: UniTech - Sankarankovil
        var utSkl = await _context.Branches.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.BranchCode == "UT-SKL");
        if (utSkl == null)
        {
            utSkl = new Branch { TenantId = tenant.Id, BranchCode = "UT-SKL" };
            _context.Branches.Add(utSkl);
        }
        utSkl.CompanyId = unitechCompany.Id;
        utSkl.BranchCode = "UT-SKL";
        utSkl.Name = "UniTech – Sankarankovil";
        utSkl.IsMainBranch = false;
        utSkl.IsActive = true;
        utSkl.AddressLine1 = "715, Near New Bus Stand, Thiruvenkatam Salai";
        utSkl.City = "Sankrankovil, Tenkasi";
        utSkl.State = "Tamilnadu";
        utSkl.StateCode = "33";
        utSkl.Pincode = "627756";
        utSkl.Phone = "9487857565";
        utSkl.Email = "unitechsnkl2020@gmail.com";
        utSkl.InvoicePrefix = "UT-SKL";

        // Deactivate old mock branch BR-SRD-01 and its obsolete counter/stock so only 5 official branches appear
        var oldSrd = await _context.Branches.FirstOrDefaultAsync(b => b.TenantId == tenant.Id && b.BranchCode == "BR-SRD-01");
        if (oldSrd != null)
        {
            oldSrd.IsActive = false;
            var oldSrdCounters = await _context.Counters.Where(c => c.BranchId == oldSrd.Id).ToListAsync();
            foreach (var oc in oldSrdCounters)
            {
                oc.IsActive = false;
                oc.IsDeleted = true;
            }
            var oldSrdStocks = await _context.BranchStocks.Where(bs => bs.BranchId == oldSrd.Id && !bs.IsDeleted).ToListAsync();
            foreach (var os in oldSrdStocks)
            {
                os.IsDeleted = true;
            }
        }

        await _context.SaveChangesAsync();

        var fiveBranches = new[] { tstpSkl, tstpVlg, utMdu, utTnv, utSkl };

        // 4. Counters for each branch
        foreach (var branch in fiveBranches)
        {
            var counter = await _context.Counters.FirstOrDefaultAsync(c => c.BranchId == branch.Id && c.IsActive && !c.IsDeleted);
            if (counter == null)
            {
                _context.Counters.Add(new Counter
                {
                    TenantId = tenant.Id,
                    BranchId = branch.Id,
                    CounterCode = $"CTR-{branch.BranchCode}",
                    Name = $"{branch.Name} Counter 1",
                    CounterType = CounterType.RetailPOS,
                    IsActive = true
                });
            }
            else if (branch.BranchCode == "TSTP-VLG" && counter.CounterCode == "CTR-03")
            {
                counter.Name = "T.S. Tharun Paints – Vennilingapuram Counter 1";
            }
        }
        await _context.SaveChangesAsync();

        // 5. Invoice Sequences for each branch (Separate sequence for each branch under its company)
        foreach (var branch in fiveBranches)
        {
            var taxSeq = await _context.InvoiceSequences.FirstOrDefaultAsync(s =>
                s.TenantId == tenant.Id && s.BranchId == branch.Id && s.DocumentType == DocumentType.GstTaxInvoice && s.FinancialYear == "2026-27");

            if (taxSeq == null)
            {
                _context.InvoiceSequences.Add(new InvoiceSequence
                {
                    TenantId = tenant.Id,
                    CompanyId = branch.CompanyId,
                    BranchId = branch.Id,
                    DocumentType = DocumentType.GstTaxInvoice,
                    Prefix = branch.InvoicePrefix ?? "INV",
                    FinancialYear = "2026-27",
                    CurrentNumber = 0
                });
            }
            else
            {
                taxSeq.CompanyId = branch.CompanyId;
                taxSeq.Prefix = branch.InvoicePrefix ?? taxSeq.Prefix;
            }

            var memoSeq = await _context.InvoiceSequences.FirstOrDefaultAsync(s =>
                s.TenantId == tenant.Id && s.BranchId == branch.Id && s.DocumentType == DocumentType.NonGstRetailBill && s.FinancialYear == "2026-27");

            if (memoSeq == null)
            {
                _context.InvoiceSequences.Add(new InvoiceSequence
                {
                    TenantId = tenant.Id,
                    CompanyId = branch.CompanyId,
                    BranchId = branch.Id,
                    DocumentType = DocumentType.NonGstRetailBill,
                    Prefix = $"{branch.InvoicePrefix}/MEMO",
                    FinancialYear = "2026-27",
                    CurrentNumber = 0
                });
            }
            else
            {
                memoSeq.CompanyId = branch.CompanyId;
            }
        }
        await _context.SaveChangesAsync();

        // 6. User Access: Owner gets access to all 5 branches
        var ownerUser = await _context.Users.FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.Username == "tharunadmin");
        if (ownerUser != null)
        {
            foreach (var branch in fiveBranches)
            {
                var access = await _context.UserBranchAccesses.FirstOrDefaultAsync(a => a.UserId == ownerUser.Id && a.BranchId == branch.Id);
                if (access == null)
                {
                    _context.UserBranchAccesses.Add(new UserBranchAccess
                    {
                        UserId = ownerUser.Id,
                        BranchId = branch.Id,
                        IsDefault = (branch.BranchCode == "TSTP-SKL")
                    });
                }
            }
        }

        // Cashier 1: tharuncashier (T.S. Tharun Paints branches)
        var tharunCashier = await _context.Users.FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.Username == "tharuncashier");
        if (tharunCashier != null)
        {
            var accessSkl = await _context.UserBranchAccesses.FirstOrDefaultAsync(a => a.UserId == tharunCashier.Id && a.BranchId == tstpSkl.Id);
            if (accessSkl == null)
            {
                _context.UserBranchAccesses.Add(new UserBranchAccess
                {
                    UserId = tharunCashier.Id,
                    BranchId = tstpSkl.Id,
                    IsDefault = true
                });
            }
            var accessVlg = await _context.UserBranchAccesses.FirstOrDefaultAsync(a => a.UserId == tharunCashier.Id && a.BranchId == tstpVlg.Id);
            if (accessVlg == null)
            {
                _context.UserBranchAccesses.Add(new UserBranchAccess
                {
                    UserId = tharunCashier.Id,
                    BranchId = tstpVlg.Id,
                    IsDefault = false
                });
            }
        }

        // Cashier 2: unitechcashier (UniTech branches)
        var cashierRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Cashier");
        var unitechCashier = await _context.Users.FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.Username == "unitechcashier");
        if (unitechCashier == null && cashierRole != null)
        {
            unitechCashier = new User
            {
                TenantId = tenant.Id,
                Username = "unitechcashier",
                Email = "cashier@unitechchemicals.com",
                FullName = "UniTech Cashier",
                PasswordHash = _passwordHasher.HashPassword("Cashier@123"),
                IsSuperAdmin = false,
                IsActive = true
            };
            _context.Users.Add(unitechCashier);
            await _context.SaveChangesAsync();

            _context.UserRoles.Add(new UserRole
            {
                UserId = unitechCashier.Id,
                RoleId = cashierRole.Id
            });

            _context.UserBranchAccesses.AddRange(
                new UserBranchAccess { UserId = unitechCashier.Id, BranchId = utMdu.Id, IsDefault = true },
                new UserBranchAccess { UserId = unitechCashier.Id, BranchId = utTnv.Id, IsDefault = false },
                new UserBranchAccess { UserId = unitechCashier.Id, BranchId = utSkl.Id, IsDefault = false }
            );
        }

        await _context.SaveChangesAsync();

        // 7. Ensure Dedicated 5-Branch Single-Scope Counter Users & SuperAdmin
        await EnsureProductionUsersAsync(tenant.Id, resetPasswordsForDefaults: false);

        // 8. BranchStock for all 5 branches
        await SeedTenantInitialStockAsync(tenant, fiveBranches);

        // 9. Backfill any historical sales without CompanyId from Branch mapping
        var salesToFix = await _context.Sales.Where(s => s.TenantId == tenant.Id && s.CompanyId == null).ToListAsync();
        if (salesToFix.Any())
        {
            var branchCompanyMap = await _context.Branches.ToDictionaryAsync(b => b.Id, b => b.CompanyId);
            foreach (var sale in salesToFix)
            {
                if (branchCompanyMap.TryGetValue(sale.BranchId, out var cid))
                {
                    sale.CompanyId = cid;
                }
            }
            await _context.SaveChangesAsync();
        }

        _logger.LogInformation("Multi-company (2 Companies) and 5 Branches architecture successfully initialized and synced for {TenantName}.", tenant.Name);
    }

    public async Task SyncCompanyAndBranchProfilesAsync(CancellationToken cancellationToken = default)
    {
        var tenant = await _context.Tenants.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Code == "TSTP" && !t.IsDeleted, cancellationToken)
            ?? await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => !t.IsDeleted, cancellationToken);

        if (tenant == null) return;

        var tharunCompany = await _context.Companies.IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.TenantId == tenant.Id && (c.GSTIN == "33EXLPS0720R2ZV" || c.TradeName.Contains("Tharun")), cancellationToken);
        if (tharunCompany != null)
        {
            tharunCompany.AddressLine1 = "DOOR NO-695, THIRUVENKADAM ROAD, NEAR NEW BUS STAND";
            tharunCompany.City = "Sankarankoil, Tenkasi";
            tharunCompany.State = "Tamil Nadu";
            tharunCompany.Pincode = "627756";
            tharunCompany.Phone = "97505 07565";
            tharunCompany.Email = "t.s.tharunpaints@gmail.com";
        }

        var unitechCompany = await _context.Companies.IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.TenantId == tenant.Id && (c.GSTIN == "33EXLPS0720R1ZW" || c.TradeName.Contains("UniTech")), cancellationToken);
        if (unitechCompany != null)
        {
            unitechCompany.Phone = "9487857565";
            unitechCompany.Email = "unitechmdu2013@gmail.com";
        }

        var branches = await _context.Branches.IgnoreQueryFilters()
            .Where(b => b.TenantId == tenant.Id && !b.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var b in branches)
        {
            switch (b.BranchCode)
            {
                case "TSTP-SKL":
                    b.AddressLine1 = "DOOR NO-695, THIRUVENKADAM ROAD, NEAR NEW BUS STAND";
                    b.City = "Sankarankoil, Tenkasi";
                    b.State = "Tamil Nadu";
                    b.Pincode = "627756";
                    b.Phone = "97505 07565";
                    b.Email = "t.s.tharunpaints@gmail.com";
                    break;
                case "UT-MDU":
                    b.Phone = "9487857565";
                    b.Email = "unitechmdu2013@gmail.com";
                    break;
                case "UT-TNV":
                    b.AddressLine1 = "ANBU NAGAR ,SWIMMING FOOL STREET, PERUMALPURAM";
                    b.City = "TIRUNELVELI";
                    b.State = "Tamil Nadu";
                    b.Pincode = "627007";
                    b.Phone = "9487857565";
                    b.Email = "unitechmdu2013@gmail.com";
                    break;
                case "UT-SKL":
                    b.AddressLine1 = "715, Near New Bus Stand, Thiruvenkatam Salai";
                    b.City = "Sankrankovil, Tenkasi";
                    b.State = "Tamilnadu";
                    b.Pincode = "627756";
                    b.Phone = "9487857565";
                    b.Email = "unitechsnkl2020@gmail.com";
                    break;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> EnsureProductionUsersAsync(
        Guid? targetTenantId = null,
        bool resetPasswordsForDefaults = false,
        CancellationToken cancellationToken = default)
    {
        var ensuredUsernames = new List<string>();

        var superAdminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Platform Super Admin", cancellationToken);
        var ownerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Tenant Owner", cancellationToken);
        var cashierRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Cashier", cancellationToken);

        var tenant = targetTenantId.HasValue
            ? await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == targetTenantId.Value, cancellationToken)
            : await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Code == "TSTP" && !t.IsDeleted, cancellationToken)
              ?? await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => !t.IsDeleted, cancellationToken);

        if (tenant == null)
        {
            return ensuredUsernames;
        }

        var branches = await _context.Branches.IgnoreQueryFilters()
            .Where(b => b.TenantId == tenant.Id && b.IsActive && !b.IsDeleted)
            .ToListAsync(cancellationToken);

        // 1. Ensure SuperAdmin (Developer Login - universal access across all branches and ERP features)
        var superAdmin = await _context.Users.IgnoreQueryFilters()
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Username == "superadmin" && !u.IsDeleted, cancellationToken);

        if (superAdmin == null && superAdminRole != null)
        {
            superAdmin = new User
            {
                Username = "superadmin",
                Email = "admin@adityapos.com",
                FullName = "Developer Super Admin",
                PasswordHash = _passwordHasher.HashPassword("AdminPassword@123"),
                IsSuperAdmin = true,
                IsActive = true
            };
            _context.Users.Add(superAdmin);
            await _context.SaveChangesAsync(cancellationToken);

            _context.UserRoles.Add(new UserRole
            {
                UserId = superAdmin.Id,
                RoleId = superAdminRole.Id
            });
            await _context.SaveChangesAsync(cancellationToken);
        }
        else if (superAdmin != null)
        {
            superAdmin.IsSuperAdmin = true;
            superAdmin.IsActive = true;
            if (resetPasswordsForDefaults)
            {
                superAdmin.PasswordHash = _passwordHasher.HashPassword("AdminPassword@123");
            }
            if (superAdminRole != null && !superAdmin.UserRoles.Any(ur => ur.RoleId == superAdminRole.Id))
            {
                _context.UserRoles.Add(new UserRole { UserId = superAdmin.Id, RoleId = superAdminRole.Id });
            }
        }
        if (superAdmin != null) ensuredUsernames.Add(superAdmin.Username);

        // 2. Ensure Owner Admin (Shop Proprietor - all 5 branches business access)
        var owner = await _context.Users.IgnoreQueryFilters()
            .Include(u => u.UserRoles)
            .Include(u => u.BranchAccesses)
            .FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.Username == "tharunadmin" && !u.IsDeleted, cancellationToken);

        if (owner != null)
        {
            if (resetPasswordsForDefaults)
            {
                owner.PasswordHash = _passwordHasher.HashPassword("TharunOwner@123");
            }
            foreach (var br in branches)
            {
                if (!owner.BranchAccesses.Any(ba => ba.BranchId == br.Id))
                {
                    _context.UserBranchAccesses.Add(new UserBranchAccess
                    {
                        UserId = owner.Id,
                        BranchId = br.Id,
                        IsDefault = br.BranchCode == "TSTP-SKL"
                    });
                }
            }
            ensuredUsernames.Add(owner.Username);
        }

        // 3. Ensure 5 Dedicated Single-Branch Counter Logins
        var branchSpecs = new (string Username, string BranchCode, string FullName, string Email, string DefaultPassword)[]
        {
            ("MDU-UNITECH",  "UT-MDU",   "UniTech Madurai Counter Staff",        "mdu@unitechchemicals.com",  "UNITECH@2026"),
            ("TNV-UNITECH",  "UT-TNV",   "UniTech Tirunelveli Counter Staff",    "tnv@unitechchemicals.com",  "UNITECH@2026"),
            ("SNKL-UNITECH", "UT-SKL",   "UniTech Sankarankovil Counter Staff",  "snkl@unitechchemicals.com", "UNITECH@2026"),
            ("SNKL-THARUN",  "TSTP-SKL", "T.S. Tharun Sankarankovil Counter",    "snkl@tharunpaints.com",     "THARUN@2026"),
            ("VLG-THARUN",   "TSTP-VLG", "T.S. Tharun Vennilingapuram Counter",  "vlg@tharunpaints.com",      "THARUN@2026"),
        };

        foreach (var spec in branchSpecs)
        {
            var targetBranch = branches.FirstOrDefault(b => b.BranchCode.Equals(spec.BranchCode, StringComparison.OrdinalIgnoreCase));
            if (targetBranch == null) continue;

            var staff = await _context.Users.IgnoreQueryFilters()
                .Include(u => u.UserRoles)
                .Include(u => u.BranchAccesses)
                .FirstOrDefaultAsync(u => u.Username == spec.Username && !u.IsDeleted, cancellationToken);

            if (staff == null)
            {
                staff = new User
                {
                    TenantId = tenant.Id,
                    Username = spec.Username,
                    Email = spec.Email,
                    FullName = spec.FullName,
                    PasswordHash = _passwordHasher.HashPassword(spec.DefaultPassword),
                    IsSuperAdmin = false,
                    IsActive = true
                };
                _context.Users.Add(staff);
                await _context.SaveChangesAsync(cancellationToken);

                if (cashierRole != null)
                {
                    _context.UserRoles.Add(new UserRole { UserId = staff.Id, RoleId = cashierRole.Id });
                }

                _context.UserBranchAccesses.Add(new UserBranchAccess
                {
                    UserId = staff.Id,
                    BranchId = targetBranch.Id,
                    IsDefault = true
                });
                await _context.SaveChangesAsync(cancellationToken);
            }
            else
            {
                if (resetPasswordsForDefaults)
                {
                    staff.PasswordHash = _passwordHasher.HashPassword(spec.DefaultPassword);
                }
                if (cashierRole != null && !staff.UserRoles.Any(ur => ur.RoleId == cashierRole.Id))
                {
                    _context.UserRoles.Add(new UserRole { UserId = staff.Id, RoleId = cashierRole.Id });
                }
                // Enforce single-branch lock if unconfigured
                if (!staff.BranchAccesses.Any())
                {
                    _context.UserBranchAccesses.Add(new UserBranchAccess
                    {
                        UserId = staff.Id,
                        BranchId = targetBranch.Id,
                        IsDefault = true
                    });
                }
                await _context.SaveChangesAsync(cancellationToken);
            }

            ensuredUsernames.Add(staff.Username);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return ensuredUsernames;
    }

    private static string FormatModuleName(string code)
    {
        return code switch
        {
            "GST_BILLING" => "GST Tax Invoice Billing",
            "BARCODE_SCANNING" => "Barcode Scanner Integration",
            "MANUAL_SEARCH" => "Fast Product & Variant Manual Search",
            "BATCH_EXPIRY" => "Batch Numbers & Expiry Management",
            "WEIGHING_SCALE" => "Weighing Scale Integration",
            "CUSTOMER_CREDIT" => "Customer Khata & Credit Balance",
            "BRANCH_TRANSFERS" => "Multi-Branch Stock Transfers",
            "ADVANCED_REPORTS" => "Audited Accounting & Profit Reports",
            "EXCEL_IMPORT" => "Excel Migration & Opening Stock Import",
            _ => code
        };
    }
}
