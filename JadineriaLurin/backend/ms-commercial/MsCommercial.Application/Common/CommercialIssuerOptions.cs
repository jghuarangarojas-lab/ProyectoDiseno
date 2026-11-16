namespace MsCommercial.Application.Common;

/// <summary>Datos fiscales del emisor usados en el XML UBL 2.1 y el ticket PDF.</summary>
public sealed class CommercialIssuerOptions
{
    public const string SectionName = "Issuer";

    public string Ruc { get; set; } = "20512345678";
    public string RazonSocial { get; set; } = "Jardineria Lurín Smart S.A.C.";
    public string NombreComercial { get; set; } = "Jardinería Lurín Smart";
    public string Direccion { get; set; } = "Av. San Pedro 450";
    public string Ubigeo { get; set; } = "150116";
    public string Departamento { get; set; } = "Lima";
    public string Provincia { get; set; } = "Lima";
    public string Distrito { get; set; } = "Lurín";
    public string Email { get; set; } = "ventas@jardineria-lurin.pe";
    public string Telefono { get; set; } = "(01) 555-0101";
    public string Moneda { get; set; } = "PEN";
}
