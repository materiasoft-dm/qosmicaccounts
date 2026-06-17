using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using QosmicAccounts.Data;
using QosmicAccounts.Services;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={builder.Environment.ContentRootPath}/QosmicAccounts.db"));

// JWT Auth
var jwtKey = builder.Configuration["Jwt:Key"] ?? "QosmicAccountsSecretKey2026!@#$%^&*()";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "QosmicAccounts";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.Request.Cookies.TryGetValue("jwt", out var cookieToken))
                    context.Token = cookieToken;
                return Task.CompletedTask;
            }
        };
    });

// Authorization: permission handler + dynamic policies per permission key
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionHandler>();

builder.Services.AddAuthorization(options =>
{
    // Register one policy per permission key — checked by PermissionHandler via RequireClaim
    var permissionKeys = new[]
    {
        // Dashboard
        "dashboard.view",
        // Customers
        "customers.view", "customers.create", "customers.edit", "customers.delete",
        // Invoices
        "invoices.view", "invoices.create", "invoices.edit", "invoices.delete", "invoices.send",
        // Payments
        "payments.view", "payments.create", "payments.delete", "payments.stripe",
        // Reports
        "reports.view",
        // Employees
        "employees.view", "employees.create", "employees.edit", "employees.delete",
        // Settings / Users
        "settings.view", "users.view", "users.create", "users.edit", "users.delete",
        // Roles
        "roles.view", "roles.create", "roles.edit", "roles.delete"
    };

    foreach (var key in permissionKeys)
    {
        options.AddPolicy(key, policy =>
            policy.Requirements.Add(new PermissionRequirement(key)));
    }

    // Admin role bypass policy
    options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
});

// Services
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<InvoiceService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<StripeService>();
builder.Services.AddScoped<EmployeeService>();

// MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Auto-migrate database
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Seed admin user
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    AuthService.SeedAdmin(db);
}

if (app.Environment.IsProduction())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();