// Veterinary Clinic Appointment and Patient Tracking System - application entry point
using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Mcp;
using VetClinic.Models;
using VetClinic.Services;

// Decimal separator is forced to a dot regardless of machine locale, because browser
// number inputs always submit values with a dot (avoids "12.5" being parsed as 125).
var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;
CultureInfo.CurrentCulture = culture;
CultureInfo.CurrentUICulture = culture;

var builder = WebApplication.CreateBuilder(args);

// Database: EF Core + SQLite. Connection string comes from the "DefaultConnection"
// value in appsettings.json (a SQLite file; no password involved).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Could not find the 'DefaultConnection' connection string.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// Shows EF Core errors and pending migrations in the development environment.
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// MVC (controllers + views) services
builder.Services.AddControllersWithViews();

// Service layer: MVC, REST API and MCP all use the same service.
builder.Services.AddScoped<IAppointmentService, AppointmentService>();

// Identity and roles (Admin, Vet, Member). Password rules are relaxed so the
// assignment's fixed admin password ("sau") can be used.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 3;
        options.Password.RequiredUniqueChars = 1;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// API requests (/api) are not redirected to the login page when unauthorized; they get 401/403.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// MVC works with cookies; MCP clients use a Bearer token instead.
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);

// MCP server: tools identify the signed-in user via HttpContext.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<AppointmentMcpTools>();

var app = builder.Build();

// Migrate the database on startup and seed roles, the admin account, and working hours.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (db.Database.GetMigrations().Any())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        // Lets the app still run before a migration has been generated; tables are
        // created directly. Run 'dotnet ef migrations add InitialCreate' before submitting.
        app.Logger.LogWarning("No migrations found; creating the database with EnsureCreated. " +
                              "Run 'dotnet ef migrations add InitialCreate' first.");
        await db.Database.EnsureCreatedAsync();
    }

    await IdentitySeed.RunAsync(scope.ServiceProvider, app.Configuration);
    await WorkingHoursSeed.RunAsync(db);
    await DemoDataSeed.RunAsync(db);
}

if (app.Environment.IsDevelopment())
{
    // Lets an unapplied migration be applied straight from the browser.
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Friendly error page for status codes like 404.
app.UseStatusCodePagesWithReExecute("/Home/StatusMessage", "?code={0}");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Area route for the Admin panel.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP token endpoint: sign in with email and password, and use the returned accessToken
// as an "Authorization: Bearer <token>" header on subsequent requests.
app.MapPost("/api/auth/login", async (LoginRequest request, SignInManager<ApplicationUser> signInManager) =>
{
    signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;
    var result = await signInManager.PasswordSignInAsync(request.Email, request.Password,
        isPersistent: false, lockoutOnFailure: true);
    return result.Succeeded ? Results.Empty : Results.Unauthorized();
});

app.MapMcp("/mcp")
    .RequireAuthorization(policy => policy
        .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
        .RequireAuthenticatedUser());

app.Run();

record LoginRequest(string Email, string Password);
