namespace Auth.Domain.Common;

public abstract class BaseEntity
{
    /// <summary>
    /// Identificador interno. Se conserva por compatibilidad con el esquema inicial.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Identificador público usado en JWT (`sub`), DTOs y trazabilidad entre microservicios.
    /// </summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Alias semántico requerido por el contrato de dominio.</summary>
    public DateTime CreatedAt
    {
        get => CreatedAtUtc;
        set => CreatedAtUtc = value;
    }
}
