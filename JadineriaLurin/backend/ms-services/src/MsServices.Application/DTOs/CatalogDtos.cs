using MsServices.Domain.Enums;

namespace MsServices.Application.DTOs;

public sealed class ServicioCatalogoDto
{
    public Guid Id { get; init; }
    public string Nombre { get; init; } = null!;
    public string Descripcion { get; init; } = null!;
    public CategoriaServicio Categoria { get; init; }
    public decimal PrecioReferencial { get; init; }
    public string? ImagenUrl { get; init; }
    public bool Activo { get; init; }
}
