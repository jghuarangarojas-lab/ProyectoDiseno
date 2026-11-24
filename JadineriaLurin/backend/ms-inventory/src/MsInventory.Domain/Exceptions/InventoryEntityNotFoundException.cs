namespace MsInventory.Domain.Exceptions;

public sealed class InventoryEntityNotFoundException : DomainException
{
    public string EntityName { get; }
    public Guid EntityId { get; }

    public InventoryEntityNotFoundException(string entityName, Guid entityId)
        : base($"No se encontró {entityName} con id '{entityId}'.")
    {
        EntityName = entityName;
        EntityId = entityId;
    }
}
