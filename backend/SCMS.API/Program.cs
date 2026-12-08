
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SCMS.Application.Interfaces;
using SCMS.Infrastructure.Data;
using SCMS.Infrastructure.Security;
using SCMS.Core.Entities;
using SCMS.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// --------------------------------------------------
// CORS
// --------------------------------------------------

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        var allowedOrigins =
            builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? new[] { "http://localhost:5173" };

        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// --------------------------------------------------
// Controllers and Swagger
// --------------------------------------------------

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter a valid JWT Bearer token."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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

// --------------------------------------------------
// PostgreSQL connection
// Read from appsettings / User Secrets / environment
// --------------------------------------------------

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Database connection string 'DefaultConnection' is missing.");
}

builder.Services.AddDbContext<ScmsDbContext>(options =>
    options.UseNpgsql(connectionString));

// --------------------------------------------------
// Dependency Injection
// --------------------------------------------------

builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ISupplierService, SupplierService>();

builder.Services.AddScoped<ISaleService, SaleService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IStockLockingService, StockLockingService>();

builder.Services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
builder.Services.AddScoped<IPurchaseReceiptService, PurchaseReceiptService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IStockReconciliationService, StockReconciliationService>();

builder.Services.AddScoped<ICustomerFeedbackService, CustomerFeedbackService>();
builder.Services.AddScoped<IFollowUpService, FollowUpService>();
builder.Services.AddScoped<ILoyaltyDiscountService, LoyaltyDiscountService>();
builder.Services.AddScoped<ISalesReportService, SalesReportService>();

builder.Services.AddHttpContextAccessor();

// --------------------------------------------------
// JWT Authentication
// --------------------------------------------------

var jwtSecretKey = builder.Configuration["Jwt:SecretKey"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtSecretKey) || jwtSecretKey.Length < 32)
{
    throw new InvalidOperationException(
        "JWT SecretKey is missing or too short. Configure it using User Secrets.");
}

if (string.IsNullOrWhiteSpace(jwtIssuer))
{
    throw new InvalidOperationException("JWT Issuer is missing.");
}

if (string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException("JWT Audience is missing.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            RoleClaimType = ClaimTypes.Role,

            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSecretKey))
        };
    });

// --------------------------------------------------
// Authorization Policies
// --------------------------------------------------

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        "AdministratorOnly",
        policy => policy.RequireRole("Administrator"));

    options.AddPolicy(
        "ManagerOrAdministrator",
        policy => policy.RequireRole("Administrator", "Manager"));

    options.AddPolicy(
        "SalesAccess",
        policy => policy.RequireRole("Administrator", "Manager", "Cashier"));

    options.AddPolicy(
        "InventoryAccess",
        policy => policy.RequireRole("Administrator", "Manager", "Inventory Staff"));

    options.AddPolicy(
        "CustomerAccess",
        policy => policy.RequireRole("Administrator", "Manager", "Cashier"));

    options.AddPolicy(
        "PurchaseAccess",
        policy => policy.RequireRole("Administrator", "Manager", "Inventory Staff"));

    options.AddPolicy(
        "ReportsAccess",
        policy => policy.RequireRole("Administrator", "Manager"));

    options.AddPolicy(
        "AuditLogsAccess",
        policy => policy.RequireRole("Administrator"));
});

// --------------------------------------------------
// Build Application
// --------------------------------------------------

var app = builder.Build();

// --------------------------------------------------
// Swagger
// --------------------------------------------------

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// --------------------------------------------------
// HTTP Middleware
// --------------------------------------------------

app.UseHttpsRedirection();

app.UseCors("Frontend");

app.UseAuthentication();

// --------------------------------------------------
// Authenticated User Validation
// --------------------------------------------------

app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var userIdValue =
            context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");

        if (Guid.TryParse(userIdValue, out var userId))
        {
            try
            {
                using var scope = context.RequestServices.CreateScope();

                var dbContext =
                    scope.ServiceProvider.GetRequiredService<ScmsDbContext>();

                var user = await dbContext.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.UserId == userId,
                        context.RequestAborted);

                if (user is null || !user.IsActive)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status401Unauthorized;

                    return;
                }
            }
            catch
            {
                context.Response.StatusCode =
                    StatusCodes.Status503ServiceUnavailable;

                return;
            }
        }
    }

    await next();
});

// --------------------------------------------------
// Authorization and Endpoints
// --------------------------------------------------

app.UseAuthorization();

app.MapControllers();

if (args.Contains("--bootstrap-admin"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("Administrator bootstrap is only allowed in the Development environment.");
        return;
    }

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ScmsDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

    // Ensure roles exist without automatic startup seeding.
    var roleInitializer = new RoleInitializer(db);
    await roleInitializer.InitializeAsync();

    var username = Environment.GetEnvironmentVariable("SCMS_BOOTSTRAP_USERNAME") ?? "admin";
    var password = Environment.GetEnvironmentVariable("SCMS_BOOTSTRAP_PASSWORD");
    var fullName = Environment.GetEnvironmentVariable("SCMS_BOOTSTRAP_FULLNAME") ?? "System Administrator";

    if (string.IsNullOrWhiteSpace(username))
        throw new InvalidOperationException("SCMS_BOOTSTRAP_USERNAME is required.");
    if (string.IsNullOrWhiteSpace(password))
        throw new InvalidOperationException("SCMS_BOOTSTRAP_PASSWORD is required.");
    if (password.Length < 8)
        throw new InvalidOperationException("SCMS_BOOTSTRAP_PASSWORD must be at least 8 characters.");
    if (password.Equals(username, StringComparison.Ordinal))
        throw new InvalidOperationException("SCMS_BOOTSTRAP_PASSWORD must not equal the username.");

    var existingUser = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
    if (existingUser is not null)
    {
        Console.WriteLine($"Administrator bootstrap skipped: user '{username}' already exists.");
        return;
    }

    var adminRole = await db.Roles.FirstOrDefaultAsync(r => r.RoleName == "Administrator");
    if (adminRole is null)
        throw new InvalidOperationException("Administrator role was not found.");

    var now = DateTime.UtcNow;
    var user = new User
    {
        UserId = Guid.NewGuid(),
        RoleId = adminRole.RoleId,
        Username = username,
        PasswordHash = hasher.HashPassword(password),
        FullName = fullName,
        IsActive = true,
        CreatedAt = now,
        UpdatedAt = now
    };

    db.Users.Add(user);
    await db.SaveChangesAsync();

    Console.WriteLine($"Administrator bootstrap completed for user '{username}'.");
    return;
}

if (args.Contains("--seed"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("Database seeding is only allowed in the Development environment.");
        return;
    }

    await DevelopmentDataSeeder.SeedAsync(app.Services);
    Console.WriteLine("Sample data seeding finished.");
    return;
}

app.Run();
