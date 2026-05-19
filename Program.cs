using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Globalization;
using System.Text;
using GlobalTaskApp.Data;
using GlobalTaskApp.Models;

var builder = WebApplication.CreateBuilder(args);

// Database Configuration: PostgreSQL is the default runtime database.
var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(defaultConnection))
{
    throw new InvalidOperationException("Connection string 'DefaultConnection' is required. Configure PostgreSQL before starting the app.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(defaultConnection, npgsql =>
        npgsql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));

// Identity Configuration
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options => {
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// JWT Authentication Configuration
var jwtKey = builder.Configuration["Jwt:Key"] ?? "SuperSecretKeyForGlobalTaskApp12345678901234567890";
builder.Services.AddAuthentication()
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = true;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "GlobalTaskApp",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "GlobalTaskAppUsers",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

// Internationalization (i18n) Configuration
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

builder.Services.AddControllersWithViews()
    .AddViewLocalization(LanguageViewLocationExpanderFormat.Suffix)
    .AddDataAnnotationsLocalization();

// CORS Configuration
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? ["https://localhost:7030", "https://localhost:8443"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSecureOrigins",
        policy => policy
            .WithOrigins(allowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials());
});

var app = builder.Build();
var enableHttpsRedirection = builder.Configuration.GetValue("App:EnableHttpsRedirection", false);

// Advanced Security Hardening: Security Headers Middleware
app.Use(async (context, next) =>
{
    // Prevent Clickjacking
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    // Prevent MIME-sniffing
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    // Content Security Policy (CSP)
    context.Response.Headers.Append("Content-Security-Policy", "default-src 'self'; script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net; style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com; font-src 'self' https://cdnjs.cloudflare.com data:; img-src 'self' data:;");
    // XSS Protection header (legacy but still useful for older browsers)
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    await next();
});

// Localization Middleware
var supportedCultures = new[] { "en", "ar", "fr", "es" };
var localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture(supportedCultures[0])
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures);

localizationOptions.ApplyCurrentCultureToResponseHeaders = true;

app.UseRequestLocalization(localizationOptions);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // Explicitly configure HSTS middleware
    app.UseHsts();
}

app.UseStatusCodePages(async context =>
{
    if (context.HttpContext.Response.StatusCode == (int)HttpStatusCode.NotFound)
    {
        await context.HttpContext.Response.WriteAsync("Not Found");
    }
});

if (enableHttpsRedirection)
{
    app.UseHttpsRedirection();
}
app.UseStaticFiles();
app.UseRouting();

// Enable CORS
app.UseCors("AllowSecureOrigins");

// Authentication must be placed before Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapGet("/health", async (AppDbContext db) =>
{
    var canConnect = await db.Database.CanConnectAsync();
    return canConnect
        ? Results.Ok(new { status = "ok", database = "postgres" })
        : Results.Problem("Database connection failed.", statusCode: 503);
});

// Auto-apply migrations on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.Run();
