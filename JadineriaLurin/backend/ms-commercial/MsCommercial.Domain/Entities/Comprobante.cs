using MsCommercial.Domain.Enums;
using MsCommercial.Domain.Exceptions;

namespace MsCommercial.Domain.Entities;

public class Comprobante
{
    /// <summary>Umbral SUNAT: las boletas por encima requieren DNI del cliente.</summary>
    public const decimal UmbralBoletaIdentificada = 700.00m;

    public Guid Id { get; private set; }
    public Guid VentaId { get; private set; }
    public Venta? Venta { get; private set; }
    public string Serie { get; private set; } = null!;
    public int NumeroCorrelativo { get; private set; }
    public TipoComprobante Tipo { get; private set; }
    public EstadoSunat EstadoSunat { get; private set; }
    public string XmlContent { get; private set; } = string.Empty;
    public string XmlDigestValue { get; private set; } = string.Empty;
    public string? CdrResponse { get; private set; }
    /// <summary>Motivo de la última contingencia; el CDR recibido nunca se sobrescribe.</summary>
    public string? ContingenciaMotivo { get; private set; }
    /// <summary>Reintentos automáticos ya programados (backoff acotado).</summary>
    public int SunatRetryAttempts { get; private set; }
    /// <summary>Próxima ventana del worker; null cuando no hay reintento pendiente.</summary>
    public DateTime? NextSunatRetryAtUtc { get; private set; }
    public string QrData { get; private set; } = string.Empty;
    public string PdfUrl { get; private set; } = string.Empty;
    public DateTime FechaEmision { get; private set; }

    private Comprobante()
    {
    }

    public string NumeroCompleto => $"{Serie}-{NumeroCorrelativo:00000000}";

    public bool PuedeReintentarse => EstadoSunat == EstadoSunat.EnContingencia;

    /// <summary>El worker sólo reclama comprobantes cuya ventana ya venció.</summary>
    public bool TieneReintentoAutomaticoPendiente =>
        PuedeReintentarse && NextSunatRetryAtUtc is not null && NextSunatRetryAtUtc <= DateTime.UtcNow;

    private static readonly TimeSpan[] BackoffSunat =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(15),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(1)
    ];

    public static Comprobante Crear(
        Guid ventaId,
        TipoComprobante tipo,
        string serie,
        int numeroCorrelativo,
        Venta venta,
        DateTime? fechaEmision = null)
    {
        ArgumentNullException.ThrowIfNull(venta);

        if (ventaId != venta.Id)
            throw new CommercialDomainException("El comprobante debe estar asociado a la venta procesada.");

        if (numeroCorrelativo <= 0)
            throw new ComprobanteInvalidoException("El correlativo del comprobante debe ser mayor a cero.");

        var serieNormalizada = (serie ?? string.Empty).Trim().ToUpperInvariant();

        switch (tipo)
        {
            case TipoComprobante.Factura:
                ValidarFactura(serieNormalizada, venta);
                break;

            case TipoComprobante.Boleta:
                ValidarBoleta(serieNormalizada, venta);
                break;

            default:
                throw new ComprobanteInvalidoException($"Tipo de comprobante no soportado: '{tipo}'.");
        }

        return new Comprobante
        {
            Id = Guid.NewGuid(),
            VentaId = ventaId,
            Serie = serieNormalizada,
            NumeroCorrelativo = numeroCorrelativo,
            Tipo = tipo,
            EstadoSunat = EstadoSunat.Borrador,
            FechaEmision = (fechaEmision ?? DateTime.UtcNow).ToUniversalTime()
        };
    }

    public void RegistrarXml(string xml, string digestValue, string qrData)
    {
        if (string.IsNullOrWhiteSpace(xml))
            throw new ComprobanteInvalidoException("El XML UBL 2.1 generado está vacío.");

        if (string.IsNullOrWhiteSpace(digestValue))
            throw new ComprobanteInvalidoException("El digest SHA-256 del XML es obligatorio.");

        if (string.IsNullOrWhiteSpace(qrData))
            throw new ComprobanteInvalidoException("Los datos del código QR son obligatorios.");

        XmlContent = xml;
        XmlDigestValue = digestValue;
        QrData = qrData;
        EstadoSunat = EstadoSunat.EnviadoSunat;
    }

    public void MarcarAceptado(string cdrResponse)
    {
        if (string.IsNullOrWhiteSpace(cdrResponse))
            throw new ComprobanteInvalidoException("El CDR de SUNAT es obligatorio para aceptar el comprobante.");

        EstadoSunat = EstadoSunat.Aceptado;
        CdrResponse = cdrResponse;
        NextSunatRetryAtUtc = null;
    }

    public void MarcarRechazado(string cdrResponse)
    {
        if (string.IsNullOrWhiteSpace(cdrResponse))
            throw new ComprobanteInvalidoException("El CDR de rechazo de SUNAT es obligatorio.");

        EstadoSunat = EstadoSunat.Rechazado;
        CdrResponse = cdrResponse;
    }

    public void MarcarContingencia(string motivo)
    {
        var detalle = string.IsNullOrWhiteSpace(motivo)
            ? "SUNAT no respondió dentro del tiempo esperado. Comprobante emitido en contingencia."
            : motivo.Trim();

        EstadoSunat = EstadoSunat.EnContingencia;
        ContingenciaMotivo = detalle;

        // Si SUNAT ya había devuelto un CDR, se conserva: un reintento fallido
        // no debe destruir la prueba de la comunicación previa con el OSE.
        var cdrPrevio = CdrResponse?.TrimStart();
        if (cdrPrevio is null || !cdrPrevio.StartsWith("<", StringComparison.Ordinal))
            CdrResponse = detalle;

        ProgramarReintentoAutomatico();
    }

    /// <summary>
    /// Backoff acotado (1/5/15/30/60 min). Tras 5 intentos se deja de programar
    /// automáticamente y queda sólo el reenvío manual desde el API.
    /// </summary>
    private void ProgramarReintentoAutomatico()
    {
        if (SunatRetryAttempts >= BackoffSunat.Length)
        {
            NextSunatRetryAtUtc = null;
            return;
        }

        var indice = Math.Min(SunatRetryAttempts, BackoffSunat.Length - 1);
        NextSunatRetryAtUtc = DateTime.UtcNow.Add(BackoffSunat[indice]);
        SunatRetryAttempts++;
    }

    public void ReabrirParaReintento()
    {
        if (!PuedeReintentarse)
            throw new ComprobanteNoReintentableException(EstadoSunat.ToCode());

        EstadoSunat = EstadoSunat.EnviadoSunat;

        // Un reintento manual o del worker toma posesión del comprobante: se
        // limpia la ventana para que otra réplica no lo reclame a la vez.
        NextSunatRetryAtUtc = null;
    }

    public void RegistrarPdf(string pdfUrl)
    {
        if (string.IsNullOrWhiteSpace(pdfUrl))
            throw new ComprobanteInvalidoException("La URL del ticket PDF es obligatoria.");

        PdfUrl = pdfUrl;
    }

    private static void ValidarFactura(string serie, Venta venta)
    {
        if (!string.Equals(serie, TipoComprobanteExtensions.SerieFactura, StringComparison.Ordinal))
            throw new ComprobanteInvalidoException(
                $"Una factura debe emitirse con serie {TipoComprobanteExtensions.SerieFactura} (recibido '{serie}').");

        if (venta.ClienteTipoDoc != ClienteTipoDoc.RUC)
            throw new ComprobanteInvalidoException("Una factura exige que el cliente tenga RUC.");

        if (string.IsNullOrWhiteSpace(venta.ClienteNumeroDoc) || venta.ClienteNumeroDoc.Length != 11)
            throw new ComprobanteInvalidoException("El RUC del cliente debe tener exactamente 11 dígitos para emitir una factura.");
    }

    private static void ValidarBoleta(string serie, Venta venta)
    {
        if (!string.Equals(serie, TipoComprobanteExtensions.SerieBoleta, StringComparison.Ordinal))
            throw new ComprobanteInvalidoException(
                $"Una boleta debe emitirse con serie {TipoComprobanteExtensions.SerieBoleta} (recibido '{serie}').");

        if (venta.Total <= UmbralBoletaIdentificada)
            return;

        if (venta.ClienteTipoDoc != ClienteTipoDoc.DNI)
            throw new ComprobanteInvalidoException(
                $"Una boleta mayor a S/ {UmbralBoletaIdentificada:0.00} exige DNI del cliente.");

        if (string.IsNullOrWhiteSpace(venta.ClienteNumeroDoc) || venta.ClienteNumeroDoc.Length != 8)
            throw new ComprobanteInvalidoException("El DNI del cliente debe tener exactamente 8 dígitos para boletas mayores a S/ 700.00.");
    }
}
