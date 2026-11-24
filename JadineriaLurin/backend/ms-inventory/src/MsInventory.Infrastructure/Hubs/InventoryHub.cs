namespace MsInventory.Infrastructure.Hubs;

public sealed class InventoryHub : Microsoft.AspNetCore.SignalR.Hub
{
}

public static class InventoryHubEvents
{
    /// <summary>Evento legacy consumido por el catálogo visual anterior.</summary>
    public const string LowStockAlert = "LowStockAlert";

    /// <summary>Contrato nuevo solicitado para la SPA.</summary>
    public const string ReceiveLowStockAlert = "ReceiveLowStockAlert";

    public const string ReceiveExpirationAlert = "ReceiveExpirationAlert";
}
