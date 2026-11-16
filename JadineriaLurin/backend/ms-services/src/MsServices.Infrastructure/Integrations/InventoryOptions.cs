namespace MsServices.Infrastructure.Integrations;

public sealed class InventoryOptions
{
    public const string SectionName = "Integrations:Inventory";

    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "http://localhost:5213";
    public string PricePath { get; set; } = "/api/inventory/products/{id}/price";
    public int TimeoutSeconds { get; set; } = 5;
}
