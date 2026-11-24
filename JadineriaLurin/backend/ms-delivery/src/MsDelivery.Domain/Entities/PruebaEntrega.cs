using MsDelivery.Domain.Exceptions;

namespace MsDelivery.Domain.Entities;

/// <summary>Prueba de entrega (POD) asociada 1:1 a una orden.</summary>
public class PruebaEntrega
{
    public Guid Id { get; set; }
    public Guid OrdenDespachoId { get; set; }
    public OrdenDespacho? OrdenDespacho { get; set; }
    public string FirmaClienteBase64 { get; set; } = null!;
    public string FotoEvidenciaUrl { get; set; } = null!;
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public DateTime FechaEntrega { get; set; }
    public string ConstanciaPdfUrl { get; set; } = null!;
    public string? Observaciones { get; set; }

    public static PruebaEntrega Crear(
        Guid ordenDespachoId,
        string firmaClienteBase64,
        string fotoEvidenciaUrl,
        double latitud,
        double longitud,
        DateTime fechaEntrega,
        string constanciaPdfUrl,
        string? observaciones)
    {
        var prueba = new PruebaEntrega
        {
            Id = Guid.NewGuid(),
            OrdenDespachoId = ordenDespachoId,
            FirmaClienteBase64 = firmaClienteBase64 ?? string.Empty,
            FotoEvidenciaUrl = fotoEvidenciaUrl ?? string.Empty,
            Latitud = latitud,
            Longitud = longitud,
            FechaEntrega = fechaEntrega,
            ConstanciaPdfUrl = constanciaPdfUrl ?? string.Empty,
            Observaciones = observaciones
        };

        prueba.ValidarIntegridad();
        return prueba;
    }

    public void AsignarConstancia(string constanciaPdfUrl)
    {
        if (string.IsNullOrWhiteSpace(constanciaPdfUrl))
            throw new PruebaEntregaIncompletaException("la constancia PDF no fue generada.");

        ConstanciaPdfUrl = constanciaPdfUrl;
    }

    public void ValidarIntegridad()
    {
        if (string.IsNullOrWhiteSpace(FirmaClienteBase64) ||
            !Convert.TryFromBase64String(FirmaClienteBase64, new byte[FirmaClienteBase64.Length], out _))
            throw new PruebaEntregaIncompletaException("la firma digital en Base64 es obligatoria y debe ser válida.");

        if (string.IsNullOrWhiteSpace(FotoEvidenciaUrl))
            throw new PruebaEntregaIncompletaException("la fotografía de evidencia es obligatoria.");

        if (double.IsNaN(Latitud) || double.IsInfinity(Latitud) || Latitud is < -90 or > 90 ||
            double.IsNaN(Longitud) || double.IsInfinity(Longitud) || Longitud is < -180 or > 180)
            throw new CoordenadasInvalidasException(Latitud, Longitud);

        if (FechaEntrega == default)
            throw new PruebaEntregaIncompletaException("la fecha de entrega es obligatoria.");
    }
}
