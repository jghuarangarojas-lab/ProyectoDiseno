using MsServices.Domain.Exceptions;

namespace MsServices.Domain.Entities;

/// <summary>Contrato formal firmado digitalmente (relación 1:1 con el proyecto).</summary>
public class Contrato
{
    public Guid Id { get; private set; }
    public Guid ProyectoId { get; private set; }
    public DateTime FechaFirma { get; private set; }
    public string FirmaClienteBase64 { get; private set; } = null!;
    public string IpCliente { get; private set; } = null!;
    public string? CoordenadasGps { get; private set; }
    public string HashSha256 { get; private set; } = null!;
    public string PdfUrl { get; private set; } = null!;
    public string? FirmadoPor { get; private set; }
    public ProyectoPaisajismo? Proyecto { get; private set; }

    private Contrato()
    {
    }

    public static Contrato Firmar(
        Guid proyectoId,
        string firmaClienteBase64,
        string ipCliente,
        string? coordenadasGps,
        string hashSha256,
        string pdfUrl,
        string? firmadoPor,
        DateTime fechaFirma)
    {
        if (proyectoId == Guid.Empty)
            throw new DomainException("El contrato debe pertenecer a un proyecto.");

        if (string.IsNullOrWhiteSpace(firmaClienteBase64))
            throw new DomainException("La firma del cliente es obligatoria.");

        if (string.IsNullOrWhiteSpace(ipCliente))
            throw new DomainException("No fue posible registrar la IP del cliente.");

        if (string.IsNullOrWhiteSpace(hashSha256))
            throw new DomainException("No fue posible calcular el hash del contrato.");

        if (string.IsNullOrWhiteSpace(pdfUrl))
            throw new DomainException("El contrato debe tener un PDF asociado.");

        return new Contrato
        {
            Id = Guid.NewGuid(),
            ProyectoId = proyectoId,
            FechaFirma = fechaFirma,
            FirmaClienteBase64 = firmaClienteBase64.Trim(),
            IpCliente = ipCliente.Trim(),
            CoordenadasGps = string.IsNullOrWhiteSpace(coordenadasGps) ? null : coordenadasGps.Trim(),
            HashSha256 = hashSha256.Trim(),
            PdfUrl = pdfUrl.Trim(),
            FirmadoPor = string.IsNullOrWhiteSpace(firmadoPor) ? null : firmadoPor.Trim()
        };
    }
}
