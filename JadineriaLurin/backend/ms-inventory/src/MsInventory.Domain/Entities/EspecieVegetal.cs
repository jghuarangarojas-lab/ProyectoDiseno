using MsInventory.Domain.Enums;
using MsInventory.Domain.Exceptions;

namespace MsInventory.Domain.Entities;

/// <summary>Raíz de agregado del catálogo biológico. El stock vivo se distribuye en lotes.</summary>
public class EspecieVegetal
{
    public Guid Id { get; set; }
    public Guid CategoriaId { get; set; }
    public string Sku { get; set; } = null!;
    public string NombreComun { get; set; } = null!;
    public string NombreCientifico { get; set; } = null!;
    public TipoPlanta TipoPlanta { get; set; }
    public int TiempoMaduracionDias { get; set; }
    public decimal PrecioUnitario { get; set; }
    public string? ImagenUrl { get; set; }
    public bool Activo { get; set; } = true;

    public Categoria? Categoria { get; set; }
    public ICollection<LoteCultivo> Lotes { get; set; } = new List<LoteCultivo>();

    public static EspecieVegetal Crear(
        Guid categoriaId,
        string sku,
        string nombreComun,
        string nombreCientifico,
        TipoPlanta tipoPlanta,
        int tiempoMaduracionDias,
        decimal precioUnitario,
        string? imagenUrl = null)
    {
        if (categoriaId == Guid.Empty)
            throw new DomainException("La categoría de la especie es obligatoria.");
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("El SKU de la especie es obligatorio.");
        if (string.IsNullOrWhiteSpace(nombreComun))
            throw new DomainException("El nombre común de la especie es obligatorio.");
        if (string.IsNullOrWhiteSpace(nombreCientifico))
            throw new DomainException("El nombre científico de la especie es obligatorio.");
        if (tiempoMaduracionDias < 0)
            throw new DomainException("El tiempo de maduración no puede ser negativo.");
        if (precioUnitario < 0)
            throw new DomainException("El precio unitario no puede ser negativo.");

        return new EspecieVegetal
        {
            Id = Guid.NewGuid(),
            CategoriaId = categoriaId,
            Sku = sku.Trim(),
            NombreComun = nombreComun.Trim(),
            NombreCientifico = nombreCientifico.Trim(),
            TipoPlanta = tipoPlanta,
            TiempoMaduracionDias = tiempoMaduracionDias,
            PrecioUnitario = precioUnitario,
            ImagenUrl = string.IsNullOrWhiteSpace(imagenUrl) ? null : imagenUrl.Trim(),
            Activo = true
        };
    }
}
