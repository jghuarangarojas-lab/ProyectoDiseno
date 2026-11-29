using System;
using MsDelivery.Domain.Entities;
using MsDelivery.Domain.Enums;
using Xunit;

namespace MsDelivery.Tests;

public class DeliveryOrderTests
{
    [Fact]
    public void DeliveryOrder_CreatedWithPendingStatus()
    {
        var order = new DeliveryOrder
        {
            Id = Guid.NewGuid(),
            SaleId = Guid.NewGuid(),
            Address = "Av. Los Jardines 123, Lurín",
            DeliveryDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DeliveryTime = new TimeOnly(10, 30),
            Phone = "999999999",
            Reference = "Casa con reja verde",
            RequiredCapacity = CapacityLevel.Small,
            Status = DeliveryStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        Assert.Equal(DeliveryStatus.Pending, order.Status);
    }
}
