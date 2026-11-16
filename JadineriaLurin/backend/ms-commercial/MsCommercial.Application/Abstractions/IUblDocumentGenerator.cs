using MsCommercial.Domain.Entities;

namespace MsCommercial.Application.Abstractions;

public sealed record UblDocument(string Xml, string DigestValue, string QrData);

/// <summary>Genera el XML UBL 2.1 firmado (digest SHA-256 + QR SUNAT).</summary>
public interface IUblDocumentGenerator
{
    UblDocument Generate(Venta venta, Comprobante comprobante);
}
