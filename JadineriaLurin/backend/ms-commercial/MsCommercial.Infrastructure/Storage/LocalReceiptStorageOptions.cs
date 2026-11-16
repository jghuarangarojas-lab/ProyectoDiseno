namespace MsCommercial.Infrastructure.Storage;

public sealed class LocalReceiptStorageOptions
{
    public const string SectionName = "ReceiptStorage";

    public string RootPath { get; set; } = "storage";

    /// <summary>Ruta pública del endpoint que sirve el PDF (a través del gateway).</summary>
    public string PublicPath { get; set; } = "/api/commercial/invoices";
}
