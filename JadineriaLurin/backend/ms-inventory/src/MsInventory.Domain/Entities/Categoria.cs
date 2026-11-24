using MsInventory.Domain.Enums;
using MsInventory.Domain.Exceptions;

namespace MsInventory.Domain.Entities;

public class Categoria
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = null!;
    public string? Descripcion { get; set; }
    public TipoCatalogo TipoCatalogo { get; set; }
    public bool Activo { get; set; } = true;

    public ICollection<EspecieVegetal> Especies { get; set; } = new List<EspecieVegetal>();
    public ICollection<ProductoInsumo> Insumos { get; set; } = new List<ProductoInsumo>();

    public static Categoria Crear(string nombre, TipoCatalogo tipoCatalogo, string? descripcion = null)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("El nombre de la categoría es obligatorio.");

        return new Categoria
        {
            Id = Guid.NewGuid(),
            Nombre = nombre.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim(),
            TipoCatalogo = tipoCatalogo,
            Activo = true
        };
    }
}
