using MercadoPagoTracker.Api.Auth;
using MercadoPagoTracker.Api.Endpoints;
using MercadoPagoTracker.Infrastructure;
using MercadoPagoTracker.Infrastructure.Identity;
using MercadoPagoTracker.Infrastructure.Persistence;
using MercadoPagoTracker.Infrastructure.Realtime;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "Frontend";

// --- Servicios ---
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? new[] { "http://localhost:5173" };

        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // imprescindible: el refresh token viaja en cookie httpOnly cross-origin
    });
});

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Default")!, name: "postgres");

builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// --- Migraciones automáticas al arrancar (simple para MVP; en producción real
// se preferiría un paso explícito de release, pero esto evita pasos manuales ahora) ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    await SeedAdminUserAsync(scope.ServiceProvider, app.Configuration);
}

// --- Middleware pipeline ---
app.UseCors(FrontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");

app.MapAuthEndpoints();
app.MapWebhookEndpoints();
app.MapIncomeEndpoints();

app.MapHub<IncomeHub>("/hubs/income").RequireAuthorization();

app.Run();

/// <summary>
/// Crea el primer usuario admin desde configuración/secrets si todavía no existe
/// ningún usuario en la base. Evita tener que exponer un endpoint público de
/// registro y evita contraseñas hardcodeadas en el código fuente.
/// </summary>
static async Task SeedAdminUserAsync(IServiceProvider services, IConfiguration configuration)
{
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

    const string adminRole = "Admin";
    if (!await roleManager.RoleExistsAsync(adminRole))
    {
        await roleManager.CreateAsync(new IdentityRole<Guid>(adminRole));
    }

    var adminEmail = configuration["Seed:AdminEmail"];
    var adminPassword = configuration["Seed:AdminPassword"];

    if (string.IsNullOrEmpty(adminEmail) || string.IsNullOrEmpty(adminPassword))
        return; // sin configuración de seed, no se crea nada (entorno ya tiene usuarios, o se cargan a mano)

    var existente = await userManager.FindByEmailAsync(adminEmail);
    if (existente is not null) return;

    var admin = new ApplicationUser
    {
        UserName = adminEmail,
        Email = adminEmail,
        NombreCompleto = "Administrador",
        EmailConfirmed = true
    };

    var resultado = await userManager.CreateAsync(admin, adminPassword);
    if (resultado.Succeeded)
    {
        await userManager.AddToRoleAsync(admin, adminRole);
    }
}
