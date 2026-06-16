using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MercadoPagoTracker.Application.Ports;
using MercadoPagoTracker.Domain.Common;
using MercadoPagoTracker.Domain.Aggregates;
using MercadoPagoTracker.Infrastructure.Identity;

namespace MercadoPagoTracker.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    private readonly IServiceProvider _serviceProvider;

    public AppDbContext(DbContextOptions<AppDbContext> options, IServiceProvider serviceProvider)
        : base(options)
    {
        _serviceProvider = serviceProvider;
    }

    // =========================================================================
    // CORRECCIÓN: Definición de DbSets para que compilen los repositorios
    // =========================================================================
    public DbSet<Transaccion> Transacciones { get; set; }
    public DbSet<CuentaMercadoPago> CuentasMercadoPago { get; set; }
    public DbSet<OutboxEvent> OutboxEvents { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    // =========================================================================

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // 1. Antes de guardar en la BD, extraemos todos los eventos de dominio acumulados en las entidades
        var domainEntities = ChangeTracker
            .Entries<AggregateRoot>()
            .Where(x => x.Entity.DomainEvents != null && x.Entity.DomainEvents.Any())
            .ToList();

        var domainEvents = domainEntities
            .SelectMany(x => x.Entity.DomainEvents)
            .ToList();

        // 2. Guardamos los cambios en Postgres (Patrón Unit of Work)
        var result = await base.SaveChangesAsync(cancellationToken);

        // 3. Si se guardó todo con éxito y había eventos, los despachamos de forma segura
        if (domainEvents.Any())
        {
            // CreateScope previene fallos de ciclo de vida (Scoped leaks) tanto en runtime como en migraciones
            using var scope = _serviceProvider.CreateScope();
            var dispatcher = scope.ServiceProvider.GetService<IDomainEventDispatcher>();
            
            if (dispatcher != null)
            {
                // Despachamos el lote completo al DomainEventDispatcher
                await dispatcher.DispatchAsync(domainEvents, cancellationToken);
                
                // 4. Limpiamos los eventos de las entidades para que no se vuelvan a ejecutar en el futuro
                foreach (var entityEntry in domainEntities)
                {
                    entityEntry.Entity.ClearDomainEvents(); // Cambia este método si tu entidad base usa otro nombre para vaciar la lista
                }
            }
        }

        return result;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}