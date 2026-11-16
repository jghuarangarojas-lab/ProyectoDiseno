using Microsoft.EntityFrameworkCore;
using MsDelivery.Domain.Entities;
using MsDelivery.Domain.Enums;

namespace MsDelivery.Infrastructure.Persistence;

public static class DeliveryDbContextSeed
{
    private static readonly Guid CarlosId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid RosaId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly Guid JorgeId = Guid.Parse("11111111-1111-1111-1111-111111111103");
    private static readonly Guid MariaId = Guid.Parse("11111111-1111-1111-1111-111111111104");

    public static async Task SeedAsync(DeliveryDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        if (!await dbContext.Drivers.AnyAsync(cancellationToken))
        {
            dbContext.Drivers.AddRange(
                new Driver
                {
                    Id = CarlosId,
                    Name = "Carlos Mendoza",
                    Phone = "+51987654321",
                    VehicleType = VehicleType.Motorcycle,
                    MaxCapacity = CapacityLevel.Small,
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new Driver
                {
                    Id = RosaId,
                    Name = "Rosa Quispe",
                    Phone = "+51987111222",
                    VehicleType = VehicleType.Van,
                    MaxCapacity = CapacityLevel.Medium,
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new Driver
                {
                    Id = JorgeId,
                    Name = "Jorge Huamán",
                    Phone = "+51987333444",
                    VehicleType = VehicleType.Truck,
                    MaxCapacity = CapacityLevel.Large,
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                },
                new Driver
                {
                    Id = MariaId,
                    Name = "María Torres",
                    Phone = "+51987555666",
                    VehicleType = VehicleType.Motorcycle,
                    MaxCapacity = CapacityLevel.Small,
                    IsActive = false,
                    CreatedAt = now,
                    UpdatedAt = now
                });

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (await dbContext.DeliveryOrders.AnyAsync(cancellationToken))
            return;

        var today = DateOnly.FromDateTime(now);

        dbContext.DeliveryOrders.AddRange(
            new DeliveryOrder
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
                SaleId = Guid.Parse("33333333-3333-3333-3333-333333333301"),
                Address = "Av. San Pedro 125, Lurín",
                DeliveryDate = today.AddDays(1),
                DeliveryTime = new TimeOnly(9, 30),
                Phone = "+51988111222",
                Reference = "Casa con reja verde, frente al parque",
                RequiredCapacity = CapacityLevel.Small,
                Status = DeliveryStatus.Pending,
                DriverId = CarlosId,
                CreatedAt = now,
                UpdatedAt = now
            },
            new DeliveryOrder
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222202"),
                SaleId = Guid.Parse("33333333-3333-3333-3333-333333333302"),
                Address = "Jr. Los Jardines 456, Lurín",
                DeliveryDate = today,
                DeliveryTime = new TimeOnly(11, 0),
                Phone = "+51988222333",
                Reference = "Edificio azul, segundo piso",
                RequiredCapacity = CapacityLevel.Medium,
                Status = DeliveryStatus.Dispatched,
                DriverId = RosaId,
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now
            },
            new DeliveryOrder
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222203"),
                SaleId = Guid.Parse("33333333-3333-3333-3333-333333333303"),
                Address = "Calle Las Begonias 789, Lurín",
                DeliveryDate = today.AddDays(-2),
                DeliveryTime = new TimeOnly(15, 45),
                Phone = "+51988333444",
                Reference = "Portón negro, costado del colegio",
                RequiredCapacity = CapacityLevel.Large,
                Status = DeliveryStatus.Delivered,
                DriverId = JorgeId,
                ProofPhotoUrl = "/files/delivery/proofs/order-203.jpg",
                DigitalSignatureUrl = "/files/delivery/signatures/order-203.png",
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddDays(-2)
            },
            new DeliveryOrder
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222204"),
                SaleId = Guid.Parse("33333333-3333-3333-3333-333333333304"),
                Address = "Av. Los Álamos 321, Lurín",
                DeliveryDate = today.AddDays(-1),
                DeliveryTime = new TimeOnly(10, 15),
                Phone = "+51988444555",
                Reference = "Casa de dos pisos con jardín frontal",
                RequiredCapacity = CapacityLevel.Small,
                Status = DeliveryStatus.Failed,
                DriverId = CarlosId,
                FailureReason = "El cliente no se encontraba en el domicilio.",
                CreatedAt = now.AddDays(-2),
                UpdatedAt = now.AddDays(-1)
            },
            new DeliveryOrder
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222205"),
                SaleId = Guid.Parse("33333333-3333-3333-3333-333333333305"),
                Address = "Jr. Las Palmeras 654, Lurín",
                DeliveryDate = today.AddDays(2),
                DeliveryTime = new TimeOnly(16, 0),
                Phone = "+51988555666",
                Reference = "Terreno cercado con malla metálica",
                RequiredCapacity = CapacityLevel.Medium,
                Status = DeliveryStatus.Pending,
                DriverId = null,
                CreatedAt = now,
                UpdatedAt = now
            });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
