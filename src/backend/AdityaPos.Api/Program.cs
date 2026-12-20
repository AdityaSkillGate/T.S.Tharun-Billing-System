using System.Text;
using System.Threading.RateLimiting;
using AdityaPos.Api.Middleware;
using AdityaPos.Api.Services;
using AdityaPos.Core.Interfaces;
using AdityaPos.Core.Interfaces.Repositories;
using AdityaPos.Infrastructure.Data;
using AdityaPos.Infrastructure.Repositories;
using AdityaPos.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

LoadDotEnvFiles();

var builder = WebApplication.CreateBuilder(args);

static void LoadDotEnvFiles()
{
    var probeRoots = new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };
    var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    foreach (var root in probeRoots)
    {
        var dir = new DirectoryInfo(root);
        for (int depth = 0; dir != null && depth < 6; depth++, dir = dir.Parent)
        {
            foreach (var fileName in new[] { ".env", ".env.local" })
            {
                var fullPath = Path.Combine(dir.FullName, fileName);
                if (!visited.Add(fullPath) || !File.Exists(fullPath)) continue;

                foreach (var rawLine in File.ReadAllLines(fullPath))
                {
                    var line = rawLine.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith('#')) continue;
                    var eqIndex = line.IndexOf('=');
                    if (eqIndex <= 0) continue;

                    var key = line[..eqIndex].Trim();
                    var val = line[(eqIndex + 1)..].Trim().Trim('"');
                    if (string.IsNullOrWhiteSpace(key)) continue;

                    if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
                    {
                        Environment.SetEnvironmentVariable(key, val);
                    }
                }
            }
        }
    }
}

// Add Controllers and HTTP Context Accessor
builder.Services.AddControllers(options =>
{
    options.ModelBinderProviders.Insert(0, new UtcDateTimeModelBinderProvider());
})
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddEndpointsApiExplorer();

// Health Checks
builder.Services.AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

// Rate Limiting Configuration
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new
        {
            status = 429,
            message = "Too many requests. Please slow down and try again later."
        }), token);
    };

    // General client sliding/fixed window rate limiter
    options.AddFixedWindowLimiter("GeneralLimiter", opt =>
    {
        opt.PermitLimit = 1000;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 20;
    });

    // Strict login rate limiter to prevent brute-force attacks
    options.AddFixedWindowLimiter("AuthLimiter", opt =>
    {
        opt.PermitLimit = 15;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });

    // External GSTIN API lookup rate limiter to prevent repeated accidental calls
    options.AddFixedWindowLimiter("GstinLookupLimiter", opt =>
    {
        opt.PermitLimit = 20;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });
});

// Database Configuration (supports ConnectionStrings:DefaultConnection, SUPABASE_DB_CONNECTION_STRING, or DATABASE_URL)
static string BuildNormalizedPostgresConnectionString(IConfiguration configuration)
{
    var raw = Environment.GetEnvironmentVariable("SUPABASE_DB_CONNECTION_STRING");
    if (string.IsNullOrWhiteSpace(raw))
        raw = Environment.GetEnvironmentVariable("DATABASE_URL");
    if (string.IsNullOrWhiteSpace(raw))
        raw = configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(raw))
        raw = "Host=localhost;Port=5432;Database=aditya_pos_db;Username=postgres;Password=postgrespassword";

    var csBuilder = new Npgsql.NpgsqlConnectionStringBuilder();
    if (raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
        raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        var uri = new Uri(raw);
        var userInfo = uri.UserInfo.Split(':', 2);
        csBuilder.Host = uri.Host;
        csBuilder.Port = uri.Port > 0 ? uri.Port : 5432;
        csBuilder.Database = uri.AbsolutePath.TrimStart('/');
        if (userInfo.Length > 0) csBuilder.Username = Uri.UnescapeDataString(userInfo[0]);
        if (userInfo.Length > 1) csBuilder.Password = Uri.UnescapeDataString(userInfo[1]);
    }
    else
    {
        csBuilder.ConnectionString = raw;
    }

    var isSupabase = !string.IsNullOrWhiteSpace(csBuilder.Host) &&
        csBuilder.Host.Contains("supabase", StringComparison.OrdinalIgnoreCase);
    if (isSupabase)
    {
        if (csBuilder.SslMode == Npgsql.SslMode.Prefer || csBuilder.SslMode == Npgsql.SslMode.Disable)
        {
            csBuilder.SslMode = Npgsql.SslMode.Require;
        }
        if (csBuilder.MaxPoolSize == 100)
        {
            csBuilder.MaxPoolSize = 15; // Safe connection pool cap for Supabase Free Tier
        }
        if (csBuilder.Port == 6543)
        {
            csBuilder.NoResetOnClose = true;
            csBuilder.MaxAutoPrepare = 0; // Required for PgBouncer transaction mode (port 6543)
        }
        if (csBuilder.Timeout == 15) csBuilder.Timeout = 30;
        if (csBuilder.CommandTimeout == 30) csBuilder.CommandTimeout = 60;
    }

    return csBuilder.ConnectionString;
}

var connectionString = BuildNormalizedPostgresConnectionString(builder.Configuration);

builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    options.UseNpgsql(connectionString, b => b.MigrationsAssembly("AdityaPos.Infrastructure"));
});

// Dependency Injection
builder.Services.AddScoped<ICurrentTenantService, CurrentTenantService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

// Repositories & Unit of Work (Repository Pattern)
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ISaleRepository, SaleRepository>();
builder.Services.AddScoped<IStockRepository, StockRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();

// Operations & Services
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICompanyBranchAuthorizationService, CompanyBranchAuthorizationService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IGstinVerificationService, GstinVerificationService>();
builder.Services.AddSingleton(new GstinApiOptions());
builder.Services.AddHttpClient<IGstinApiClient, GstinApiClient>(client =>
{
    client.BaseAddress = new Uri("https://www.gstinapi.in");
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");
    client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "AdityaPOS-ERP/1.0");
})
.ConfigurePrimaryHttpMessageHandler(() =>
{
    var handler = new SocketsHttpHandler
    {
        ConnectTimeout = TimeSpan.FromSeconds(5),
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    };

    var caPath = new[]
    {
        Environment.GetEnvironmentVariable("SSL_CERT_FILE"),
        Environment.GetEnvironmentVariable("CURL_CA_BUNDLE"),
        Environment.GetEnvironmentVariable("REQUESTS_CA_BUNDLE"),
        Environment.GetEnvironmentVariable("NODE_EXTRA_CA_CERTS")
    }.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p));

    if (!string.IsNullOrWhiteSpace(caPath))
    {
        var extraRoots = new System.Security.Cryptography.X509Certificates.X509Certificate2Collection();
        extraRoots.ImportFromPemFile(caPath);

        if (extraRoots.Count > 0)
        {
            handler.SslOptions.RemoteCertificateValidationCallback = (_, cert, _, policyErrors) =>
            {
                if (policyErrors == System.Net.Security.SslPolicyErrors.None)
                    return true;

                // Never allow name mismatch or missing certificate
                if ((policyErrors & (System.Net.Security.SslPolicyErrors.RemoteCertificateNameMismatch |
                                     System.Net.Security.SslPolicyErrors.RemoteCertificateNotAvailable)) != 0)
                    return false;

                if (cert == null)
                    return false;

                using var x509 = cert as System.Security.Cryptography.X509Certificates.X509Certificate2
                    ?? new System.Security.Cryptography.X509Certificates.X509Certificate2(cert);
                using var customChain = new System.Security.Cryptography.X509Certificates.X509Chain();
                customChain.ChainPolicy.TrustMode = System.Security.Cryptography.X509Certificates.X509ChainTrustMode.CustomRootTrust;
                customChain.ChainPolicy.CustomTrustStore.AddRange(extraRoots);
                customChain.ChainPolicy.RevocationMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.NoCheck;
                return customChain.Build(x509);
            };
        }
    }

    return handler;
});
builder.Services.AddScoped<ICustomerReceivableService, CustomerReceivableService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IStockService, InventoryService>();
builder.Services.AddScoped<ISaleService, SaleService>();
builder.Services.AddScoped<IBillingService, SaleService>();
builder.Services.AddScoped<IEstimateService, EstimateService>();
builder.Services.AddScoped<IPurchaseService, PurchaseService>();
builder.Services.AddScoped<ISupplierPayableService, SupplierPayableService>();
builder.Services.AddScoped<IReconciliationService, ReconciliationService>();
builder.Services.AddScoped<IGeneralLedgerService, GeneralLedgerService>();
builder.Services.AddScoped<ICashBankService, CashBankService>();
builder.Services.AddScoped<IExpenseAndCashService, ExpenseAndCashService>();
builder.Services.AddScoped<IGstReportingService, GstReportingService>();
builder.Services.AddScoped<IReportingService, ReportingService>();
builder.Services.AddScoped<IExcelImportService, ExcelImportService>();
builder.Services.AddScoped<IFeatureAccessService, FeatureAccessService>();
builder.Services.AddScoped<BulkStockPriceService>();
builder.Services.AddScoped<DatabaseSeeder>();
builder.Services.AddHttpClient(RenderKeepAliveOptions.HttpClientName, client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHostedService<RenderKeepAliveService>();

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["Key"] ?? "AdityaPosMasterSuperSecretKeyForJwtAuthentication2026!MustBe32BytesOrLonger";
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"] ?? "AdityaPosApi",
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"] ?? "AdityaPosClient",
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// Swagger Documentation with JWT Bearer Support
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Aditya POS Universal API",
        Version = "v1",
        Description = "Enterprise Point of Sale and Inventory Management Multi-Tenant Web API"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// CORS Configuration (supports CORS_ALLOWED_ORIGINS comma-separated list, or open cross-origin for separated frontend hosting)
var corsOriginsRaw = Environment.GetEnvironmentVariable("CORS_ALLOWED_ORIGINS");
var corsOrigins = string.IsNullOrWhiteSpace(corsOriginsRaw)
    ? Array.Empty<string>()
    : corsOriginsRaw
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(origin => origin.TrimEnd('/'))
        .Where(origin => !string.IsNullOrWhiteSpace(origin))
        .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        if (corsOrigins.Length > 0 && !corsOrigins.Contains("*"))
        {
            policy.WithOrigins(corsOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
        else
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
    });
});

// Response Compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

var renderPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(renderPort) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")) &&
    int.TryParse(renderPort, out var parsedRenderPort))
{
    builder.WebHost.UseUrls($"http://+:{parsedRenderPort}");
}

var app = builder.Build();

// Auto-seed Database on Startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
        if (pendingMigrations.Any())
        {
            await context.Database.MigrateAsync();
        }

        var resetRealCatalog = args.Contains("--reset-real-catalog", StringComparer.OrdinalIgnoreCase)
            || string.Equals(Environment.GetEnvironmentVariable("RESET_REAL_CATALOG"), "true", StringComparison.OrdinalIgnoreCase);

        if (resetRealCatalog)
        {
            var passwordHasher = services.GetRequiredService<IPasswordHasher>();
            if (!await context.Tenants.IgnoreQueryFilters().AnyAsync())
            {
                var seeder = services.GetRequiredService<DatabaseSeeder>();
                await seeder.SeedAsync();
            }
            var summary = await RealProductCatalogSeeder.PurgeSampleDataAndImportRealProductsAsync(context, passwordHasher, logger);
            logger.LogInformation("Reset summary: {Products} products, {Variants} variants, {Stocks} 0-stock branch entries.",
                summary.ProductsCreated, summary.VariantsCreated, summary.ZeroBranchStocksCreated);
            if (args.Contains("--exit-after-reset", StringComparer.OrdinalIgnoreCase))
            {
                return;
            }
        }
        else
        {
            var forceSeed = string.Equals(Environment.GetEnvironmentVariable("FORCE_SEED"), "true", StringComparison.OrdinalIgnoreCase);
            var alreadyPopulated = !forceSeed
                && await context.Tenants.IgnoreQueryFilters().AnyAsync()
                && await context.Users.IgnoreQueryFilters().AnyAsync()
                && await context.Products.IgnoreQueryFilters().AnyAsync()
                && await context.BranchStocks.IgnoreQueryFilters().AnyAsync();

            var seeder = services.GetRequiredService<DatabaseSeeder>();
            if (!alreadyPopulated)
            {
                await seeder.SeedAsync();
                logger.LogInformation("Database initialized and seeded successfully.");
            }
            else
            {
                await seeder.EnsureProductionUsersAsync();
                await seeder.SyncCompanyAndBranchProfilesAsync();
                await RealProductCatalogSeeder.SyncMissingRealProductsAsync(context, logger);
                logger.LogInformation("Database already initialized; synced production counter accounts & branch profiles.");
            }
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error while initializing the database.");
        if (args.Contains("--exit-after-reset", StringComparer.OrdinalIgnoreCase))
        {
            Environment.ExitCode = 1;
            return;
        }
    }
}

// Middleware Pipeline
app.UseCors("FrontendCors");
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

// Security Headers
app.Use(async (context, next) =>
{
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    context.Response.Headers.TryAdd("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.TryAdd("Content-Security-Policy", "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'self'; frame-ancestors 'none';");
    context.Response.Headers.TryAdd("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
    await next();
});

app.UseResponseCompression();
app.UseRateLimiter();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Aditya POS API v1");
    c.RoutePrefix = "swagger";
});

app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

// Lightweight health & keep-alive check for Render (supports GET/HEAD, bypasses rate limiting and DB)
app.MapMethods("/health", new[] { HttpMethods.Get, HttpMethods.Head }, () => Results.Ok(new
{
    status = "Healthy",
    service = "Aditya POS Web API",
    timestamp = DateTime.UtcNow,
    version = "1.0.0"
}))
.AllowAnonymous()
.DisableRateLimiting();

app.MapHealthChecks("/healthz");
app.MapControllers();

app.Run();

// Required for WebApplicationFactory in Integration Tests
public partial class Program { }
