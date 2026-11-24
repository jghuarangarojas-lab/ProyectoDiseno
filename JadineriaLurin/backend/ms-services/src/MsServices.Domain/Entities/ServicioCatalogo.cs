using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;

namespace MsServices.Domain.Entities;

/// <summary>Servicio ofertado en el catálogo público de Jardinería Lurín Smart.</summary>
public class ServicioCatalogo
{
    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string Descripcion { get; private set; } = null!;
    public CategoriaServicio Categoria { get; private set; }
    public decimal PrecioReferencial { get; private set; }
    public string? ImagenUrl { get; private set; }
    public bool Activo { get; private set; } = true;

    private ServicioCatalogo()
    {
    }

    public static ServicioCatalogo Crear(
        string nombre,
        string descripcion,
        CategoriaServicio categoria,
        decimal precioReferencial,
        string? imagenUrl)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("El nombre del servicio es obligatorio.");

        if (string.IsNullOrWhiteSpace(descripcion))
            throw new DomainException("La descripción del servicio es obligatoria.");

        if (precioReferencial < 0)
            throw new DomainException("El precio referencial no puede ser negativo.");

        return new ServicioCatalogo
        {
            Id = Guid.NewGuid(),
            Nombre = nombre.Trim(),
            Descripcion = descripcion.Trim(),
            Categoria = categoria,
            PrecioReferencial = decimal.Round(precioReferencial, 2, MidpointRounding.AwayFromZero),
            ImagenUrl = string.IsNullOrWhiteSpace(imagenUrl) ? null : imagenUrl.Trim(),
            Activo = true
        };
    }

    public void Actualizar(
        string nombre,
        string descripcion,
        CategoriaServicio categoria,
        decimal precioReferencial,
        string? imagenUrl)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("El nombre del servicio es obligatorio.");

        if (string.IsNullOrWhiteSpace(descripcion))
            throw new DomainException("La descripción del servicio es obligatoria.");

        if (precioReferencial < 0)
            throw new DomainException("El precio referencial no puede ser negativo.");

        Nombre = nombre.Trim();
        Descripcion = descripcion.Trim();
        Categoria = categoria;
        PrecioReferencial = decimal.Round(precioReferencial, 2, MidpointRounding.AwayFromZero);
        ImagenUrl = string.IsNullOrWhiteSpace(imagenUrl) ? null : imagenUrl.Trim();
    }

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;

    /// <summary>Actualiza la imagen representativa del servicio (repara URLs rotas).</summary>
    public void ActualizarImagen(string? imagenUrl) =>
        ImagenUrl = string.IsNullOrWhiteSpace(imagenUrl) ? null : imagenUrl.Trim();
}
