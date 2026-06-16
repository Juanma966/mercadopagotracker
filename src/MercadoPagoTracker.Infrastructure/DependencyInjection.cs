using Microsoft.AspNetCore.Identity;
using MercadoPagoTracker.Application.Ports;
using MercadoPagoTracker.Application.Services;
using MercadoPagoTracker.Infrastructure.BackgroundJobs;
using MercadoPagoTracker.Infrastructure.Identity;
using MercadoPagoTracker.Infrastructure.MercadoPago;
using MercadoPagoTracker.Infrastructure.Persistence;
using MercadoPagoTracker.Infrastructure.Persistence.Repositories;
using MercadoPagoTracker.Infrastructure.Realtime;
using MercadoPagoTracker.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options; // Asegurar este using para IOptions

namespace MercadoPagoTracker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        // --- Persistencia (EF Core + Postgres + snake_case) ---
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Falta configurar ConnectionStrings:Default.");

        services.AddDbContextPool<AppDbContext>(options =>
            options.UseNpgsql(connectionString)
                   .UseSnakeCaseNamingConvention());

        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped<ITransaccionRepository, TransaccionRepository>();
        services.AddScoped<ICuentaMercadoPagoRepository, CuentaMercadoPagoRepository>();
        services.AddScoped<OutboxRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        // --- Identity (Corregido para .NET 9 con AddSignInManager) ---
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 10;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddSignInManager<SignInManager<ApplicationUser>>()
            .AddEntityFrameworkStores<AppDbContext>();

        // --- Seguridad: encriptación de tokens + JWT ---
        services.AddDataProtection(); 
        services.AddSingleton<ITokenProtector, TokenProtector>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        // --- Cliente de Mercado Pago ---
        // CORRECCIÓN: En .NET 9, para bindear secciones directamente, se usa BindConfiguration u Options de esta manera fluida:
        services.AddOptions<MercadoPagoOptions>()
            .Bind(configuration.GetSection(MercadoPagoOptions.SectionName))
            .ValidateDataAnnotations(); // Buena práctica para DDD/Arquitectura limpia

        // CORRECCIÓN: Al instalar Microsoft.Extensions.Http, este método ya compilará perfectamente
        services.AddHttpClient<IMercadoPagoClient, MercadoPagoClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<MercadoPagoOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddSingleton<MercadoPagoWebhookSignatureValidator>();

        // --- Tiempo real (SignalR) ---
        // CORRECCIÓN: Al instalar Microsoft.AspNetCore.SignalR, este método compilará perfectamente
        services.AddSignalR();
        services.AddScoped<IRealtimeNotifier, SignalRNotifier>();

        // --- Casos de uso de Application (sin MediatR, inyección directa) ---
        services.AddScoped<PaymentNotificationProcessor>();
        services.AddScoped<IncomeQueryService>();

        // --- Worker de resiliencia del Outbox ---
        services.AddHostedService<OutboxProcessorService>();

        return services;
    }
}