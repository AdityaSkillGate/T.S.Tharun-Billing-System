CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "AttributeDefinitions" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Name" text NOT NULL,
        "DataType" text NOT NULL,
        "AllowedValuesJson" text,
        "IsRequired" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_AttributeDefinitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "AuditLogs" (
        "Id" uuid NOT NULL,
        "TenantId" uuid,
        "UserId" uuid,
        "UserName" text,
        "Action" text NOT NULL,
        "EntityName" text NOT NULL,
        "EntityId" text,
        "OldValuesJson" text,
        "NewValuesJson" text,
        "IpAddress" text,
        "UserAgent" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_AuditLogs" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Brands" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Description" text,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Brands" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Categories" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Description" text,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Categories" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Customers" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "Phone" text NOT NULL,
        "Email" text,
        "GSTIN" text,
        "Address" text,
        "City" text,
        "State" text,
        "StateCode" text,
        "Pincode" text,
        "CreditLimit" numeric NOT NULL,
        "OutstandingBalance" numeric NOT NULL,
        "IsWalkIn" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Customers" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "ImportJobs" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid,
        "Type" integer NOT NULL,
        "FileName" text NOT NULL,
        "FileSizeBytes" bigint NOT NULL,
        "Status" integer NOT NULL,
        "TotalRows" integer NOT NULL,
        "ValidRows" integer NOT NULL,
        "ErrorRows" integer NOT NULL,
        "UpdateExistingRecords" boolean NOT NULL,
        "CreatedByUserId" uuid,
        "CompletedAt" timestamp with time zone,
        "SummaryNotes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_ImportJobs" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "InvoiceSequences" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "DocumentType" integer NOT NULL,
        "Prefix" text NOT NULL,
        "FinancialYear" text NOT NULL,
        "CurrentNumber" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_InvoiceSequences" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Permissions" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Category" text NOT NULL,
        "Description" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Permissions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Roles" (
        "Id" uuid NOT NULL,
        "TenantId" uuid,
        "Name" text NOT NULL,
        "Description" text,
        "IsSystemRole" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Roles" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Suppliers" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "GSTIN" text,
        "Phone" text NOT NULL,
        "Email" text,
        "Address" text,
        "City" text,
        "State" text,
        "Pincode" text,
        "CreditPeriodDays" integer NOT NULL,
        "CreditLimit" numeric NOT NULL,
        "OutstandingBalance" numeric NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Suppliers" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "TaxRates" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Name" text NOT NULL,
        "RatePercentage" numeric NOT NULL,
        "CgstRate" numeric NOT NULL,
        "SgstRate" numeric NOT NULL,
        "IgstRate" numeric NOT NULL,
        "HsnCode" text,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_TaxRates" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Tenants" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Slug" text NOT NULL,
        "ProfileType" integer NOT NULL,
        "IsActive" boolean NOT NULL,
        "ContactEmail" text,
        "ContactPhone" text,
        "DatabaseConnectionString" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Tenants" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Units" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Symbol" text NOT NULL,
        "AllowDecimals" boolean NOT NULL,
        "DecimalPlaces" integer NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Units" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Users" (
        "Id" uuid NOT NULL,
        "TenantId" uuid,
        "Username" text NOT NULL,
        "Email" text NOT NULL,
        "PasswordHash" text NOT NULL,
        "FullName" text NOT NULL,
        "Phone" text,
        "IsSuperAdmin" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "LastLoginAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "UserSessions" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "TenantId" uuid,
        "BranchId" uuid,
        "CounterId" uuid,
        "StartedAt" timestamp with time zone NOT NULL,
        "EndedAt" timestamp with time zone,
        "IpAddress" text,
        "UserAgent" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_UserSessions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "SubCategories" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "CategoryId" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_SubCategories" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SubCategories_Categories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES "Categories" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "ImportErrorLogs" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ImportJobId" uuid NOT NULL,
        "RowIndex" integer NOT NULL,
        "ColumnName" text,
        "ErrorMessage" text NOT NULL,
        "Severity" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_ImportErrorLogs" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ImportErrorLogs_ImportJobs_ImportJobId" FOREIGN KEY ("ImportJobId") REFERENCES "ImportJobs" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "ImportJobRows" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ImportJobId" uuid NOT NULL,
        "RowIndex" integer NOT NULL,
        "RawDataJson" text NOT NULL,
        "Status" text NOT NULL,
        "ErrorMessage" text,
        "StagedProductName" text,
        "StagedCategory" text,
        "StagedBrand" text,
        "StagedVariantName" text,
        "StagedSku" text,
        "StagedBarcode" text,
        "StagedUnit" text,
        "StagedPurchasePrice" numeric,
        "StagedSellingPrice" numeric,
        "StagedMrp" numeric,
        "StagedOpeningStock" numeric,
        "StagedHsnCode" text,
        "StagedTaxRate" numeric,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_ImportJobRows" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ImportJobRows_ImportJobs_ImportJobId" FOREIGN KEY ("ImportJobId") REFERENCES "ImportJobs" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "RolePermissions" (
        "RoleId" uuid NOT NULL,
        "PermissionId" uuid NOT NULL,
        CONSTRAINT "PK_RolePermissions" PRIMARY KEY ("RoleId", "PermissionId"),
        CONSTRAINT "FK_RolePermissions_Permissions_PermissionId" FOREIGN KEY ("PermissionId") REFERENCES "Permissions" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_RolePermissions_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "SupplierContacts" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "SupplierId" uuid NOT NULL,
        "ContactPerson" text NOT NULL,
        "Designation" text,
        "Phone" text NOT NULL,
        "Email" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_SupplierContacts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SupplierContacts_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Companies" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "LegalName" text NOT NULL,
        "TradeName" text NOT NULL,
        "GSTIN" text,
        "PAN" text,
        "AddressLine1" text,
        "AddressLine2" text,
        "City" text,
        "State" text,
        "StateCode" text,
        "Pincode" text,
        "Country" text,
        "Phone" text,
        "Email" text,
        "Website" text,
        "Currency" text NOT NULL,
        "CurrencySymbol" text NOT NULL,
        "FinancialYearStartMonth" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Companies" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Companies_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES "Tenants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "TenantBrandings" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "LogoUrl" text,
        "HeaderTitle" text NOT NULL,
        "SubHeader" text,
        "AddressLine" text,
        "ContactInfo" text,
        "GstinLabel" text,
        "FooterNote" text,
        "TermsAndConditions" text,
        "DefaultPrintFormat" text NOT NULL,
        "ShowTaxBreakdownOnReceipt" boolean NOT NULL,
        "ShowBarcodeOnInvoice" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_TenantBrandings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TenantBrandings_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES "Tenants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "TenantInventorySettings" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "AllowNegativeStock" boolean NOT NULL,
        "DefaultLowStockThreshold" numeric NOT NULL,
        "AutoGenerateSkuIfEmpty" boolean NOT NULL,
        "SkuPrefix" text NOT NULL,
        "BarcodeMandatory" boolean NOT NULL,
        "CostingMethod" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_TenantInventorySettings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TenantInventorySettings_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES "Tenants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "TenantModules" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ModuleCode" text NOT NULL,
        "ModuleName" text NOT NULL,
        "IsEnabled" boolean NOT NULL,
        "ConfigurationJson" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_TenantModules" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TenantModules_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES "Tenants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "TenantSettings" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Group" text NOT NULL,
        "Key" text NOT NULL,
        "Value" text NOT NULL,
        "Description" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_TenantSettings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TenantSettings_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES "Tenants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "TenantTaxSettings" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "IsGstRegistered" boolean NOT NULL,
        "GSTIN" text,
        "LegalBusinessName" text,
        "TradeName" text,
        "DefaultDocumentMode" text NOT NULL,
        "IsTaxInclusivePricing" boolean NOT NULL,
        "IsCompositionScheme" boolean NOT NULL,
        "StateCode" text,
        "StateName" text,
        "RequireHsnSummary" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_TenantTaxSettings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TenantTaxSettings_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES "Tenants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "RefreshTokens" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "Token" text NOT NULL,
        "ExpiresAt" timestamp with time zone NOT NULL,
        "RevokedAt" timestamp with time zone,
        "ReplacedByToken" text,
        "CreatedByIp" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_RefreshTokens" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RefreshTokens_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "UserBranchAccesses" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "IsDefault" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_UserBranchAccesses" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserBranchAccesses_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "UserRoles" (
        "UserId" uuid NOT NULL,
        "RoleId" uuid NOT NULL,
        CONSTRAINT "PK_UserRoles" PRIMARY KEY ("UserId", "RoleId"),
        CONSTRAINT "FK_UserRoles_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserRoles_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Products" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "CategoryId" uuid NOT NULL,
        "SubCategoryId" uuid,
        "BrandId" uuid,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Description" text,
        "HsnCode" text,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Products" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Products_Brands_BrandId" FOREIGN KEY ("BrandId") REFERENCES "Brands" ("Id"),
        CONSTRAINT "FK_Products_Categories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES "Categories" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Products_SubCategories_SubCategoryId" FOREIGN KEY ("SubCategoryId") REFERENCES "SubCategories" ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Branches" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "CompanyId" uuid NOT NULL,
        "BranchCode" text NOT NULL,
        "Name" text NOT NULL,
        "IsMainBranch" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "AddressLine1" text,
        "AddressLine2" text,
        "City" text,
        "State" text,
        "StateCode" text,
        "Pincode" text,
        "Phone" text,
        "Email" text,
        "InvoicePrefix" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Branches" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Branches_Companies_CompanyId" FOREIGN KEY ("CompanyId") REFERENCES "Companies" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Branches_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES "Tenants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "ProductVariants" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "VariantName" text NOT NULL,
        "SKU" text NOT NULL,
        "PrimaryBarcode" text,
        "UnitId" uuid NOT NULL,
        "TaxRateId" uuid,
        "Size" text,
        "Colour" text,
        "Model" text,
        "AttributesJson" text,
        "PurchasePrice" numeric NOT NULL,
        "SellingPrice" numeric NOT NULL,
        "MRP" numeric NOT NULL,
        "WholesalePrice" numeric NOT NULL,
        "ReorderLevel" numeric NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_ProductVariants" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductVariants_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ProductVariants_TaxRates_TaxRateId" FOREIGN KEY ("TaxRateId") REFERENCES "TaxRates" ("Id"),
        CONSTRAINT "FK_ProductVariants_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Counters" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "CounterCode" text NOT NULL,
        "Name" text NOT NULL,
        "CounterType" integer NOT NULL,
        "IsActive" boolean NOT NULL,
        "Description" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Counters" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Counters_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Counters_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES "Tenants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "PurchaseOrders" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "SupplierId" uuid NOT NULL,
        "OrderNumber" text NOT NULL,
        "OrderDate" timestamp with time zone NOT NULL,
        "ExpectedDeliveryDate" timestamp with time zone,
        "Status" integer NOT NULL,
        "SubTotal" numeric NOT NULL,
        "TaxAmount" numeric NOT NULL,
        "DiscountAmount" numeric NOT NULL,
        "TotalAmount" numeric NOT NULL,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_PurchaseOrders" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseOrders_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseOrders_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "StockAdjustments" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "AdjustmentNumber" text NOT NULL,
        "AdjustmentDate" timestamp with time zone NOT NULL,
        "Reason" integer NOT NULL,
        "Notes" text,
        "IsApproved" boolean NOT NULL,
        "ApprovedByUserId" uuid,
        "ApprovedAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_StockAdjustments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockAdjustments_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "StockCounts" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "CountNumber" text NOT NULL,
        "CountDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "CompletedAt" timestamp with time zone,
        "CompletedByUserId" uuid,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_StockCounts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockCounts_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "StockTransfers" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "SourceBranchId" uuid NOT NULL,
        "DestinationBranchId" uuid NOT NULL,
        "TransferNumber" text NOT NULL,
        "TransferDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "DispatchedAt" timestamp with time zone,
        "DispatchedByUserId" uuid,
        "ReceivedAt" timestamp with time zone,
        "ReceivedByUserId" uuid,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_StockTransfers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockTransfers_Branches_DestinationBranchId" FOREIGN KEY ("DestinationBranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_StockTransfers_Branches_SourceBranchId" FOREIGN KEY ("SourceBranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "SupplierPayments" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "SupplierId" uuid NOT NULL,
        "BranchId" uuid,
        "PaymentNumber" text NOT NULL,
        "PaymentDate" timestamp with time zone NOT NULL,
        "Amount" numeric NOT NULL,
        "PaymentMethod" integer NOT NULL,
        "ReferenceNumber" text,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_SupplierPayments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SupplierPayments_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id"),
        CONSTRAINT "FK_SupplierPayments_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "SupplierReturns" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "SupplierId" uuid NOT NULL,
        "ReturnNumber" text NOT NULL,
        "ReturnDate" timestamp with time zone NOT NULL,
        "Reason" text NOT NULL,
        "TotalAmount" numeric NOT NULL,
        "Status" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_SupplierReturns" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SupplierReturns_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_SupplierReturns_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "BranchStocks" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "CurrentStock" numeric NOT NULL,
        "AllocatedStock" numeric NOT NULL,
        "MinStockLevel" numeric NOT NULL,
        "MaxStockLevel" numeric NOT NULL,
        "ReorderPoint" numeric NOT NULL,
        "LastStockMovementAt" timestamp with time zone NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_BranchStocks" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BranchStocks_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_BranchStocks_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "ProductAttributeValues" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "AttributeDefinitionId" uuid NOT NULL,
        "Value" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_ProductAttributeValues" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductAttributeValues_AttributeDefinitions_AttributeDefini~" FOREIGN KEY ("AttributeDefinitionId") REFERENCES "AttributeDefinitions" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ProductAttributeValues_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "ProductBarcodes" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "Barcode" text NOT NULL,
        "BarcodeType" text NOT NULL,
        "IsPrimary" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_ProductBarcodes" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductBarcodes_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "ProductPrices" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "PriceTier" text NOT NULL,
        "Price" numeric NOT NULL,
        "MinQuantity" numeric NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_ProductPrices" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductPrices_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "StockAlerts" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "AlertType" integer NOT NULL,
        "CurrentStock" numeric NOT NULL,
        "ThresholdStock" numeric NOT NULL,
        "IsResolved" boolean NOT NULL,
        "ResolvedAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_StockAlerts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockAlerts_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_StockAlerts_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "StockTransactions" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "TransactionType" integer NOT NULL,
        "QuantityIn" numeric NOT NULL,
        "QuantityOut" numeric NOT NULL,
        "BalanceAfter" numeric NOT NULL,
        "ReferenceDocument" text,
        "UserId" uuid,
        "TransactionDate" timestamp with time zone NOT NULL,
        "Reason" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_StockTransactions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockTransactions_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_StockTransactions_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "Sales" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "CounterId" uuid,
        "UserId" uuid,
        "CustomerId" uuid,
        "InvoiceNumber" text NOT NULL,
        "DocumentType" integer NOT NULL,
        "InvoiceDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "CustomerName" text NOT NULL,
        "CustomerPhone" text,
        "CustomerGstin" text,
        "CustomerAddress" text,
        "SubTotal" numeric NOT NULL,
        "ItemDiscountTotal" numeric NOT NULL,
        "BillDiscountPercentage" numeric NOT NULL,
        "BillDiscountAmount" numeric NOT NULL,
        "TotalDiscountAmount" numeric NOT NULL,
        "TaxableAmount" numeric NOT NULL,
        "CgstAmount" numeric NOT NULL,
        "SgstAmount" numeric NOT NULL,
        "IgstAmount" numeric NOT NULL,
        "TotalTaxAmount" numeric NOT NULL,
        "RoundOffAmount" numeric NOT NULL,
        "GrandTotal" numeric NOT NULL,
        "PaidAmount" numeric NOT NULL,
        "ChangeGiven" numeric NOT NULL,
        "BalanceDue" numeric NOT NULL,
        "PrimaryPaymentMethod" integer NOT NULL,
        "Notes" text,
        "CancelledAt" timestamp with time zone,
        "CancelledByUserId" uuid,
        "CancellationReason" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Sales" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Sales_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Sales_Counters_CounterId" FOREIGN KEY ("CounterId") REFERENCES "Counters" ("Id"),
        CONSTRAINT "FK_Sales_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id"),
        CONSTRAINT "FK_Sales_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "PurchaseOrderItems" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "PurchaseOrderId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "OrderedQuantity" numeric NOT NULL,
        "ReceivedQuantity" numeric NOT NULL,
        "UnitCost" numeric NOT NULL,
        "TaxRateId" uuid,
        "TaxAmount" numeric NOT NULL,
        "LineTotal" numeric NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_PurchaseOrderItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseOrderItems_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseOrderItems_PurchaseOrders_PurchaseOrderId" FOREIGN KEY ("PurchaseOrderId") REFERENCES "PurchaseOrders" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseOrderItems_TaxRates_TaxRateId" FOREIGN KEY ("TaxRateId") REFERENCES "TaxRates" ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "PurchaseReceipts" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "SupplierId" uuid NOT NULL,
        "PurchaseOrderId" uuid,
        "ReceiptNumber" text NOT NULL,
        "SupplierInvoiceNumber" text,
        "ReceiptDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "SubTotal" numeric NOT NULL,
        "TaxAmount" numeric NOT NULL,
        "TotalAmount" numeric NOT NULL,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_PurchaseReceipts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseReceipts_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseReceipts_PurchaseOrders_PurchaseOrderId" FOREIGN KEY ("PurchaseOrderId") REFERENCES "PurchaseOrders" ("Id"),
        CONSTRAINT "FK_PurchaseReceipts_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "StockAdjustmentItems" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "StockAdjustmentId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "AdjustmentType" integer NOT NULL,
        "Quantity" numeric NOT NULL,
        "UnitCost" numeric NOT NULL,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_StockAdjustmentItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockAdjustmentItems_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_StockAdjustmentItems_StockAdjustments_StockAdjustmentId" FOREIGN KEY ("StockAdjustmentId") REFERENCES "StockAdjustments" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "StockCountItems" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "StockCountId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "SystemStock" numeric NOT NULL,
        "PhysicalStock" numeric NOT NULL,
        "IsReconciled" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_StockCountItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockCountItems_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_StockCountItems_StockCounts_StockCountId" FOREIGN KEY ("StockCountId") REFERENCES "StockCounts" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "StockTransferItems" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "StockTransferId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "QuantityRequested" numeric NOT NULL,
        "QuantityDispatched" numeric NOT NULL,
        "QuantityReceived" numeric NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_StockTransferItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockTransferItems_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_StockTransferItems_StockTransfers_StockTransferId" FOREIGN KEY ("StockTransferId") REFERENCES "StockTransfers" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "SupplierReturnItems" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "SupplierReturnId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "ReturnQuantity" numeric NOT NULL,
        "UnitCost" numeric NOT NULL,
        "LineTotal" numeric NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_SupplierReturnItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SupplierReturnItems_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_SupplierReturnItems_SupplierReturns_SupplierReturnId" FOREIGN KEY ("SupplierReturnId") REFERENCES "SupplierReturns" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "SaleItems" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "SaleId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "ProductName" text NOT NULL,
        "VariantName" text NOT NULL,
        "SKU" text NOT NULL,
        "Barcode" text,
        "HsnCode" text,
        "UnitName" text NOT NULL,
        "Quantity" numeric NOT NULL,
        "UnitPrice" numeric NOT NULL,
        "UnitCost" numeric NOT NULL,
        "DiscountPercentage" numeric NOT NULL,
        "DiscountAmount" numeric NOT NULL,
        "TaxRateId" uuid,
        "TaxRatePercentage" numeric NOT NULL,
        "CgstPercentage" numeric NOT NULL,
        "SgstPercentage" numeric NOT NULL,
        "IgstPercentage" numeric NOT NULL,
        "TaxableAmount" numeric NOT NULL,
        "CgstAmount" numeric NOT NULL,
        "SgstAmount" numeric NOT NULL,
        "IgstAmount" numeric NOT NULL,
        "TotalTaxAmount" numeric NOT NULL,
        "LineTotal" numeric NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_SaleItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SaleItems_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_SaleItems_Sales_SaleId" FOREIGN KEY ("SaleId") REFERENCES "Sales" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "SalePayments" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "SaleId" uuid NOT NULL,
        "PaymentMethod" integer NOT NULL,
        "Amount" numeric NOT NULL,
        "ReferenceNumber" text,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_SalePayments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalePayments_Sales_SaleId" FOREIGN KEY ("SaleId") REFERENCES "Sales" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "SalesReturns" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BranchId" uuid NOT NULL,
        "CounterId" uuid,
        "UserId" uuid,
        "OriginalSaleId" uuid NOT NULL,
        "ReturnNumber" text NOT NULL,
        "ReturnDate" timestamp with time zone NOT NULL,
        "RefundAmount" numeric NOT NULL,
        "RefundPaymentMethod" integer NOT NULL,
        "Reason" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_SalesReturns" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalesReturns_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_SalesReturns_Sales_OriginalSaleId" FOREIGN KEY ("OriginalSaleId") REFERENCES "Sales" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_SalesReturns_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "PurchaseReceiptItems" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "PurchaseReceiptId" uuid NOT NULL,
        "ProductVariantId" uuid NOT NULL,
        "BatchNumber" text,
        "ExpiryDate" timestamp with time zone,
        "ReceivedQuantity" numeric NOT NULL,
        "UnitCost" numeric NOT NULL,
        "TaxRateId" uuid,
        "TaxAmount" numeric NOT NULL,
        "LineTotal" numeric NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_PurchaseReceiptItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseReceiptItems_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseReceiptItems_PurchaseReceipts_PurchaseReceiptId" FOREIGN KEY ("PurchaseReceiptId") REFERENCES "PurchaseReceipts" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseReceiptItems_TaxRates_TaxRateId" FOREIGN KEY ("TaxRateId") REFERENCES "TaxRates" ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE TABLE "SalesReturnItems" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "SalesReturnId" uuid NOT NULL,
        "SaleItemId" uuid,
        "ProductVariantId" uuid NOT NULL,
        "ProductName" text NOT NULL,
        "SKU" text NOT NULL,
        "Quantity" numeric NOT NULL,
        "UnitPrice" numeric NOT NULL,
        "RefundAmount" numeric NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_SalesReturnItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalesReturnItems_ProductVariants_ProductVariantId" FOREIGN KEY ("ProductVariantId") REFERENCES "ProductVariants" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_SalesReturnItems_SalesReturns_SalesReturnId" FOREIGN KEY ("SalesReturnId") REFERENCES "SalesReturns" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Branches_CompanyId" ON "Branches" ("CompanyId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Branches_TenantId_BranchCode" ON "Branches" ("TenantId", "BranchCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_BranchStocks_BranchId_CurrentStock_MinStockLevel" ON "BranchStocks" ("BranchId", "CurrentStock", "MinStockLevel");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_BranchStocks_ProductVariantId" ON "BranchStocks" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_BranchStocks_TenantId_BranchId_ProductVariantId" ON "BranchStocks" ("TenantId", "BranchId", "ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Brands_TenantId_Code" ON "Brands" ("TenantId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Categories_TenantId_Code" ON "Categories" ("TenantId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Companies_TenantId" ON "Companies" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Counters_BranchId" ON "Counters" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Counters_TenantId_BranchId_CounterCode" ON "Counters" ("TenantId", "BranchId", "CounterCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Customers_TenantId_Code" ON "Customers" ("TenantId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Customers_TenantId_Phone" ON "Customers" ("TenantId", "Phone");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ImportErrorLogs_ImportJobId" ON "ImportErrorLogs" ("ImportJobId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ImportJobRows_ImportJobId" ON "ImportJobRows" ("ImportJobId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_InvoiceSequences_TenantId_BranchId_DocumentType_FinancialYe~" ON "InvoiceSequences" ("TenantId", "BranchId", "DocumentType", "FinancialYear");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Permissions_Code" ON "Permissions" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ProductAttributeValues_AttributeDefinitionId" ON "ProductAttributeValues" ("AttributeDefinitionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ProductAttributeValues_ProductVariantId" ON "ProductAttributeValues" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ProductBarcodes_ProductVariantId" ON "ProductBarcodes" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_ProductBarcodes_TenantId_Barcode" ON "ProductBarcodes" ("TenantId", "Barcode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ProductPrices_ProductVariantId" ON "ProductPrices" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Products_BrandId" ON "Products" ("BrandId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Products_CategoryId" ON "Products" ("CategoryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Products_SubCategoryId" ON "Products" ("SubCategoryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Products_TenantId_Code" ON "Products" ("TenantId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Products_TenantId_IsActive_Name" ON "Products" ("TenantId", "IsActive", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ProductVariants_ProductId" ON "ProductVariants" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ProductVariants_TaxRateId" ON "ProductVariants" ("TaxRateId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ProductVariants_TenantId_PrimaryBarcode" ON "ProductVariants" ("TenantId", "PrimaryBarcode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ProductVariants_TenantId_ProductId_IsActive" ON "ProductVariants" ("TenantId", "ProductId", "IsActive");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_ProductVariants_TenantId_SKU" ON "ProductVariants" ("TenantId", "SKU");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_ProductVariants_UnitId" ON "ProductVariants" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseOrderItems_ProductVariantId" ON "PurchaseOrderItems" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseOrderItems_PurchaseOrderId" ON "PurchaseOrderItems" ("PurchaseOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseOrderItems_TaxRateId" ON "PurchaseOrderItems" ("TaxRateId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseOrders_BranchId" ON "PurchaseOrders" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseOrders_SupplierId" ON "PurchaseOrders" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_PurchaseOrders_TenantId_OrderNumber" ON "PurchaseOrders" ("TenantId", "OrderNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseReceiptItems_ProductVariantId" ON "PurchaseReceiptItems" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseReceiptItems_PurchaseReceiptId" ON "PurchaseReceiptItems" ("PurchaseReceiptId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseReceiptItems_TaxRateId" ON "PurchaseReceiptItems" ("TaxRateId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseReceipts_BranchId" ON "PurchaseReceipts" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseReceipts_PurchaseOrderId" ON "PurchaseReceipts" ("PurchaseOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_PurchaseReceipts_SupplierId" ON "PurchaseReceipts" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_PurchaseReceipts_TenantId_ReceiptNumber" ON "PurchaseReceipts" ("TenantId", "ReceiptNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_RefreshTokens_UserId" ON "RefreshTokens" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_RolePermissions_PermissionId" ON "RolePermissions" ("PermissionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SaleItems_ProductVariantId" ON "SaleItems" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SaleItems_SaleId" ON "SaleItems" ("SaleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SaleItems_TenantId_ProductVariantId" ON "SaleItems" ("TenantId", "ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SaleItems_TenantId_SaleId" ON "SaleItems" ("TenantId", "SaleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SalePayments_SaleId" ON "SalePayments" ("SaleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Sales_BranchId" ON "Sales" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Sales_CounterId" ON "Sales" ("CounterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Sales_CustomerId" ON "Sales" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Sales_TenantId_BranchId_InvoiceDate_Status" ON "Sales" ("TenantId", "BranchId", "InvoiceDate", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Sales_TenantId_InvoiceNumber" ON "Sales" ("TenantId", "InvoiceNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Sales_TenantId_Status_InvoiceDate" ON "Sales" ("TenantId", "Status", "InvoiceDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_Sales_UserId" ON "Sales" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SalesReturnItems_ProductVariantId" ON "SalesReturnItems" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SalesReturnItems_SalesReturnId" ON "SalesReturnItems" ("SalesReturnId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SalesReturns_BranchId" ON "SalesReturns" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SalesReturns_OriginalSaleId" ON "SalesReturns" ("OriginalSaleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_SalesReturns_TenantId_ReturnNumber" ON "SalesReturns" ("TenantId", "ReturnNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SalesReturns_UserId" ON "SalesReturns" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockAdjustmentItems_ProductVariantId" ON "StockAdjustmentItems" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockAdjustmentItems_StockAdjustmentId" ON "StockAdjustmentItems" ("StockAdjustmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockAdjustments_BranchId" ON "StockAdjustments" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_StockAdjustments_TenantId_AdjustmentNumber" ON "StockAdjustments" ("TenantId", "AdjustmentNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockAlerts_BranchId" ON "StockAlerts" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockAlerts_ProductVariantId" ON "StockAlerts" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockCountItems_ProductVariantId" ON "StockCountItems" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockCountItems_StockCountId" ON "StockCountItems" ("StockCountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockCounts_BranchId" ON "StockCounts" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_StockCounts_TenantId_CountNumber" ON "StockCounts" ("TenantId", "CountNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockTransactions_BranchId" ON "StockTransactions" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockTransactions_ProductVariantId" ON "StockTransactions" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockTransactions_TenantId_BranchId_ProductVariantId_Transa~" ON "StockTransactions" ("TenantId", "BranchId", "ProductVariantId", "TransactionDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockTransactions_TenantId_TransactionDate" ON "StockTransactions" ("TenantId", "TransactionDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockTransferItems_ProductVariantId" ON "StockTransferItems" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockTransferItems_StockTransferId" ON "StockTransferItems" ("StockTransferId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockTransfers_DestinationBranchId" ON "StockTransfers" ("DestinationBranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_StockTransfers_SourceBranchId" ON "StockTransfers" ("SourceBranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_StockTransfers_TenantId_TransferNumber" ON "StockTransfers" ("TenantId", "TransferNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SubCategories_CategoryId" ON "SubCategories" ("CategoryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SupplierContacts_SupplierId" ON "SupplierContacts" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SupplierPayments_BranchId" ON "SupplierPayments" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SupplierPayments_SupplierId" ON "SupplierPayments" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_SupplierPayments_TenantId_PaymentNumber" ON "SupplierPayments" ("TenantId", "PaymentNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SupplierReturnItems_ProductVariantId" ON "SupplierReturnItems" ("ProductVariantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SupplierReturnItems_SupplierReturnId" ON "SupplierReturnItems" ("SupplierReturnId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SupplierReturns_BranchId" ON "SupplierReturns" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_SupplierReturns_SupplierId" ON "SupplierReturns" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_SupplierReturns_TenantId_ReturnNumber" ON "SupplierReturns" ("TenantId", "ReturnNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Suppliers_TenantId_Code" ON "Suppliers" ("TenantId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_TenantBrandings_TenantId" ON "TenantBrandings" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_TenantInventorySettings_TenantId" ON "TenantInventorySettings" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_TenantModules_TenantId" ON "TenantModules" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Tenants_Code" ON "Tenants" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_TenantSettings_TenantId" ON "TenantSettings" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_TenantTaxSettings_TenantId" ON "TenantTaxSettings" ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Units_TenantId_Code" ON "Units" ("TenantId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_UserBranchAccesses_UserId" ON "UserBranchAccesses" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE INDEX "IX_UserRoles_RoleId" ON "UserRoles" ("RoleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    CREATE UNIQUE INDEX "IX_Users_Username" ON "Users" ("Username");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261125171256_InitialBaseline') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261125171256_InitialBaseline', '10.0.15');
    END IF;
END $EF$;
COMMIT;

