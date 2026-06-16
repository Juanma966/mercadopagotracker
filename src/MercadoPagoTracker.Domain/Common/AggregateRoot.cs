namespace MercadoPagoTracker.Domain.Common;

/// <summary>
/// Interfaz marcadora para todos los eventos de dominio.
/// Vive en Domain para que los Aggregates puedan levantarlos sin conocer MediatR
/// ni ningún mecanismo de publicación concreto.
/// </summary>
public interface IDomainEvent
{
    DateTime OcurridoEn { get; }
}

/// <summary>
/// Clase base para todos los Aggregate Roots del dominio.
/// Acumula eventos de dominio en memoria; es Infrastructure (el DbContext)
/// quien decide cuándo y cómo publicarlos, después de persistir.
/// </summary>
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; protected set; } = Guid.NewGuid();

    /// <summary>
    /// Eventos pendientes de publicar. Solo lectura desde fuera del Aggregate.
    /// </summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    /// <summary>
    /// Llamado por Infrastructure (AppDbContext) luego de publicar los eventos,
    /// para que no se vuelvan a publicar en el siguiente SaveChanges.
    /// </summary>
    public void ClearDomainEvents() => _domainEvents.Clear();
}
