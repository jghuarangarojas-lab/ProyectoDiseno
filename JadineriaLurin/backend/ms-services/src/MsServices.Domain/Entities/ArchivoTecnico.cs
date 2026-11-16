using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;

namespace MsServices.Domain.Entities;

/// <summary>Plano 2D, render 3D o ficha técnica asociada a un proyecto.</summary>
public class ArchivoTecnico
{
    public Guid Id { get; private set; }
    public Guid ProyectoId { get; private set; }
    public string NombreArchivo { get; private set; } = null!;
    public TipoArchivo TipoArchivo { get; private set; }
    public string UrlArchivo { get; private set; } = null!;
    public string Version { get; private set; } = null!;
    public DateTime FechaSubida { get; private set; }
    public ProyectoPaisajismo? Proyecto { get; private set; }

    private ArchivoTecnico()
    {
    }

    public static ArchivoTecnico Crear(
        Guid proyectoId,
        string nombreArchivo,
        TipoArchivo tipoArchivo,
        string urlArchivo,
        string version,
        DateTime fechaSubida)
    {
        if (proyectoId == Guid.Empty)
            throw new DomainException("El archivo debe pertenecer a un proyecto.");

        if (string.IsNullOrWhiteSpace(nombreArchivo))
            throw new DomainException("El nombre del archivo es obligatorio.");

        if (string.IsNullOrWhiteSpace(urlArchivo))
            throw new DomainException("La URL del archivo es obligatoria.");

        if (string.IsNullOrWhiteSpace(version))
            throw new DomainException("La versión del archivo es obligatoria.");

        return new ArchivoTecnico
        {
            Id = Guid.NewGuid(),
            ProyectoId = proyectoId,
            NombreArchivo = Path.GetFileName(nombreArchivo.Trim()),
            TipoArchivo = tipoArchivo,
            UrlArchivo = urlArchivo.Trim(),
            Version = version.Trim(),
            FechaSubida = fechaSubida
        };
    }
}
