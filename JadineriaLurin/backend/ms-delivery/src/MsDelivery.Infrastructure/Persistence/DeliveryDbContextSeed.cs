using System.Globalization;
using System.Text;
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
    private static readonly Guid LuisId = Guid.Parse("11111111-1111-1111-1111-111111111105");
    private static readonly Guid AnaId = Guid.Parse("11111111-1111-1111-1111-111111111106");
    private static readonly Guid PedroId = Guid.Parse("11111111-1111-1111-1111-111111111107");

    private static readonly Guid VehiculoUnoId = Guid.Parse("44444444-4444-4444-4444-444444444401");
    private static readonly Guid VehiculoDosId = Guid.Parse("44444444-4444-4444-4444-444444444402");
    private static readonly Guid VehiculoTresId = Guid.Parse("44444444-4444-4444-4444-444444444403");

    private static readonly Guid RutaUnoId = Guid.Parse("55555555-5555-5555-5555-555555555501");
    private static readonly Guid RutaDosId = Guid.Parse("55555555-5555-5555-5555-555555555502");
    private static readonly Guid RutaTresId = Guid.Parse("55555555-5555-5555-5555-555555555503");

    public static async Task SeedAsync(DeliveryDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);

        await SeedDriversAsync(dbContext, now, cancellationToken);
        await SeedLegacyOrdersAsync(dbContext, now, today, cancellationToken);
        await SeedLastMileAsync(dbContext, now, today, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedDriversAsync(
        DeliveryDbContext dbContext,
        DateTime now,
        CancellationToken cancellationToken)
    {
        // Upsert por ID fijo: puede haber repartidores de una siembra anterior
        // con otros GUID, así que no basta con preguntar si existe "algún" driver.
        var seedDrivers = new[]
        {
            new Driver { Id = CarlosId, Name = "Carlos Mendoza", Phone = "+51987654321", VehicleType = VehicleType.Motorcycle, MaxCapacity = CapacityLevel.Small, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Driver { Id = RosaId, Name = "Rosa Quispe", Phone = "+51987111222", VehicleType = VehicleType.Van, MaxCapacity = CapacityLevel.Medium, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Driver { Id = JorgeId, Name = "Jorge Huamán", Phone = "+51987333444", VehicleType = VehicleType.Truck, MaxCapacity = CapacityLevel.Large, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Driver { Id = MariaId, Name = "María Torres", Phone = "+51987555666", VehicleType = VehicleType.Motorcycle, MaxCapacity = CapacityLevel.Small, IsActive = false, CreatedAt = now, UpdatedAt = now },
            new Driver { Id = LuisId, Name = "Luis Salazar", Phone = "+51987660011", VehicleType = VehicleType.Van, MaxCapacity = CapacityLevel.Medium, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Driver { Id = AnaId, Name = "Ana Quispe", Phone = "+51987660022", VehicleType = VehicleType.Motorcycle, MaxCapacity = CapacityLevel.Small, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Driver { Id = PedroId, Name = "Pedro Rojas", Phone = "+51987660033", VehicleType = VehicleType.Truck, MaxCapacity = CapacityLevel.Large, IsActive = false, CreatedAt = now, UpdatedAt = now }
        };

        var seedIds = seedDrivers.Select(driver => driver.Id).ToList();
        var existingIds = await dbContext.Drivers
            .Where(driver => seedIds.Contains(driver.Id))
            .Select(driver => driver.Id)
            .ToListAsync(cancellationToken);

        dbContext.Drivers.AddRange(seedDrivers.Where(driver => !existingIds.Contains(driver.Id)));
        await dbContext.SaveChangesAsync(cancellationToken);

        // Siembras anteriores crearon el mismo repartidor con GUIDs distintos,
        // por eso la lista de Planificación mostraba elementos repetidos.
        // Deduplicamos por clave natural (nombre + teléfono), conservando el
        // ID fijo canónico y reasignando antes las órdenes y rutas que lo usan.
        await DeduplicateDriversAsync(dbContext, seedIds, cancellationToken);
    }

    private static async Task DeduplicateDriversAsync(
        DeliveryDbContext dbContext,
        IReadOnlyCollection<Guid> canonicalIds,
        CancellationToken cancellationToken)
    {
        var drivers = await dbContext.Drivers.ToListAsync(cancellationToken);

        var duplicateGroups = drivers
            .GroupBy(driver => DriverNaturalKey(driver.Name, driver.Phone), StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .ToList();

        if (duplicateGroups.Count == 0)
            return;

        var idsToRemove = new List<Guid>();

        foreach (var group in duplicateGroups)
        {
            // Preferimos el ID fijo del seed; si no existe, el más antiguo.
            var canonical = group
                .OrderByDescending(driver => canonicalIds.Contains(driver.Id))
                .ThenBy(driver => driver.CreatedAt)
                .First();

            var duplicates = group.Where(driver => driver.Id != canonical.Id).ToList();
            var duplicateIds = duplicates.Select(driver => driver.Id).ToList();

            var orders = await dbContext.DeliveryOrders
                .Where(order => order.DriverId.HasValue && duplicateIds.Contains(order.DriverId.Value))
                .ToListAsync(cancellationToken);
            foreach (var order in orders)
                order.DriverId = canonical.Id;

            var rutas = await dbContext.RutasDespacho
                .Where(ruta => duplicateIds.Contains(ruta.RepartidorId))
                .ToListAsync(cancellationToken);
            foreach (var ruta in rutas)
                ruta.RepartidorId = canonical.Id;

            idsToRemove.AddRange(duplicateIds);
        }

        if (idsToRemove.Count == 0)
            return;

        dbContext.Drivers.RemoveRange(drivers.Where(driver => idsToRemove.Contains(driver.Id)));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Clave natural estable: nombre sin acentos ni mayúsculas + teléfono.</summary>
    private static string DriverNaturalKey(string name, string? phone)
    {
        var normalizedName = new string(name
            .Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            .ToArray())
            .ToLowerInvariant();

        return $"{normalizedName}|{(phone ?? string.Empty).Trim().ToLowerInvariant()}";
    }

    private static async Task SeedLegacyOrdersAsync(
        DeliveryDbContext dbContext,
        DateTime now,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        // No usar un guard global: si el POS crea una orden, las de demo
        // dejarían de sembrarse. Comprobamos por ID fijo.
        var demoOrders = new List<DeliveryOrder>
        {
            new() { Id = Id(2201), SaleId = Sale(3301), Address = "Av. San Pedro 125, Lurín", DeliveryDate = today.AddDays(1), DeliveryTime = new TimeOnly(9, 30), Phone = "+51988111222", Reference = "Casa con reja verde, frente al parque", RequiredCapacity = CapacityLevel.Small, Status = DeliveryStatus.Pending, DriverId = CarlosId, CreatedAt = now, UpdatedAt = now },
            new() { Id = Id(2202), SaleId = Sale(3302), Address = "Jr. Los Jardines 456, Lurín", DeliveryDate = today, DeliveryTime = new TimeOnly(11, 0), Phone = "+51988222333", Reference = "Edificio azul, segundo piso", RequiredCapacity = CapacityLevel.Medium, Status = DeliveryStatus.Dispatched, DriverId = RosaId, CreatedAt = now.AddDays(-1), UpdatedAt = now },
            new() { Id = Id(2203), SaleId = Sale(3303), Address = "Calle Las Begonias 789, Lurín", DeliveryDate = today.AddDays(-2), DeliveryTime = new TimeOnly(15, 45), Phone = "+51988333444", Reference = "Portón negro, costado del colegio", RequiredCapacity = CapacityLevel.Large, Status = DeliveryStatus.Delivered, DriverId = JorgeId, ProofPhotoUrl = "/files/delivery/proofs/order-203.jpg", DigitalSignatureUrl = "/files/delivery/signatures/order-203.png", CreatedAt = now.AddDays(-3), UpdatedAt = now.AddDays(-2) },
            new() { Id = Id(2204), SaleId = Sale(3304), Address = "Av. Los Álamos 321, Lurín", DeliveryDate = today.AddDays(-1), DeliveryTime = new TimeOnly(10, 15), Phone = "+51988444555", Reference = "Casa de dos pisos con jardín frontal", RequiredCapacity = CapacityLevel.Small, Status = DeliveryStatus.Failed, DriverId = CarlosId, FailureReason = "El cliente no se encontraba en el domicilio.", CreatedAt = now.AddDays(-2), UpdatedAt = now.AddDays(-1) },
            new() { Id = Id(2205), SaleId = Sale(3305), Address = "Jr. Las Palmeras 654, Lurín", DeliveryDate = today.AddDays(2), DeliveryTime = new TimeOnly(16, 0), Phone = "+51988555666", Reference = "Terreno cercado con malla metálica", RequiredCapacity = CapacityLevel.Medium, Status = DeliveryStatus.Pending, DriverId = null, CreatedAt = now, UpdatedAt = now },
            new() { Id = Id(2206), SaleId = Sale(3306), Address = "Av. La Flores 88, Lurín", DeliveryDate = today.AddDays(3), DeliveryTime = new TimeOnly(8, 45), Phone = "+51988666777", Reference = "Casa blanca con portón negro", RequiredCapacity = CapacityLevel.Small, Status = DeliveryStatus.Pending, DriverId = LuisId, CreatedAt = now, UpdatedAt = now },
            new() { Id = Id(2207), SaleId = Sale(3307), Address = "Calle Hortensias 212, Pachacámac", DeliveryDate = today.AddDays(4), DeliveryTime = new TimeOnly(14, 30), Phone = "+51988777888", Reference = "Frente a la bodega La Esperanza", RequiredCapacity = CapacityLevel.Medium, Status = DeliveryStatus.Pending, DriverId = null, CreatedAt = now, UpdatedAt = now },
            new() { Id = Id(2208), SaleId = Sale(3308), Address = "Jr. Los Olivos 77, Lurín", DeliveryDate = today.AddDays(1), DeliveryTime = new TimeOnly(12, 15), Phone = "+51988888999", Reference = "Urbanización Los Olivos, casa 77", RequiredCapacity = CapacityLevel.Large, Status = DeliveryStatus.Pending, DriverId = JorgeId, CreatedAt = now, UpdatedAt = now },
            new() { Id = Id(2209), SaleId = Sale(3309), Address = "Av. Embalaje 1450, Lurín", DeliveryDate = today.AddDays(5), DeliveryTime = new TimeOnly(9, 0), Phone = "+51988999000", Reference = "Almacén con muelle de carga", RequiredCapacity = CapacityLevel.Small, Status = DeliveryStatus.Pending, DriverId = AnaId, CreatedAt = now, UpdatedAt = now },
            new() { Id = Id(2210), SaleId = Sale(3310), Address = "Calle Alhelíes 33, Lurín", DeliveryDate = today, DeliveryTime = new TimeOnly(13, 20), Phone = "+51989000111", Reference = "Casa de esquina, reja amarilla", RequiredCapacity = CapacityLevel.Medium, Status = DeliveryStatus.Dispatched, DriverId = CarlosId, CreatedAt = now.AddDays(-1), UpdatedAt = now },
            new() { Id = Id(2211), SaleId = Sale(3311), Address = "Av. Antigua Panamericana 890, Lurín", DeliveryDate = today.AddDays(1), DeliveryTime = new TimeOnly(10, 40), Phone = "+51989111222", Reference = "Local comercial, letrero verde", RequiredCapacity = CapacityLevel.Large, Status = DeliveryStatus.Dispatched, DriverId = JorgeId, CreatedAt = now, UpdatedAt = now },
            new() { Id = Id(2212), SaleId = Sale(3312), Address = "Jr. Las Dalias 19, Pachacámac", DeliveryDate = today, DeliveryTime = new TimeOnly(17, 10), Phone = "+51989222333", Reference = "Casa de una planta, portón marrón", RequiredCapacity = CapacityLevel.Small, Status = DeliveryStatus.Dispatched, DriverId = RosaId, CreatedAt = now, UpdatedAt = now },
            new() { Id = Id(2213), SaleId = Sale(3313), Address = "Av. Los Jazmines 402, Lurín", DeliveryDate = today.AddDays(-4), DeliveryTime = new TimeOnly(11, 30), Phone = "+51989333444", Reference = "Residencial Los Jazmines", RequiredCapacity = CapacityLevel.Medium, Status = DeliveryStatus.Delivered, DriverId = CarlosId, ProofPhotoUrl = "/files/delivery/proofs/order-213.jpg", DigitalSignatureUrl = "/files/delivery/signatures/order-213.png", CreatedAt = now.AddDays(-5), UpdatedAt = now.AddDays(-4) },
            new() { Id = Id(2214), SaleId = Sale(3314), Address = "Calle Claveles 61, Lurín", DeliveryDate = today.AddDays(-5), DeliveryTime = new TimeOnly(16, 20), Phone = "+51989444555", Reference = "Casa con jardín lateral", RequiredCapacity = CapacityLevel.Small, Status = DeliveryStatus.Delivered, DriverId = RosaId, ProofPhotoUrl = "/files/delivery/proofs/order-214.jpg", DigitalSignatureUrl = "/files/delivery/signatures/order-214.png", CreatedAt = now.AddDays(-6), UpdatedAt = now.AddDays(-5) },
            new() { Id = Id(2215), SaleId = Sale(3315), Address = "Av. Industrial 2310, Lurín", DeliveryDate = today.AddDays(-3), DeliveryTime = new TimeOnly(8, 10), Phone = "+51989555666", Reference = "Planta industrial, recepción", RequiredCapacity = CapacityLevel.Large, Status = DeliveryStatus.Failed, DriverId = JorgeId, FailureReason = "Dirección incorrecta, no se ubicó el local.", CreatedAt = now.AddDays(-4), UpdatedAt = now.AddDays(-3) }
        };

        var ids = demoOrders.Select(order => order.Id).ToList();
        var existingOrders = await dbContext.DeliveryOrders
            .Where(order => ids.Contains(order.Id))
            .ToListAsync(cancellationToken);
        var existingIds = existingOrders.Select(order => order.Id).ToList();

        // Siembra anterior: corregir las órdenes demo que apuntaban a sale_id
        // ficticios 33333333-... para que usen las ventas reales OD-0001....
        foreach (var demo in demoOrders)
        {
            var actual = existingOrders.FirstOrDefault(order => order.Id == demo.Id);
            if (actual is not null)
            {
                actual.SaleId = demo.SaleId;
            }
        }

        dbContext.DeliveryOrders.AddRange(demoOrders.Where(order => !existingIds.Contains(order.Id)));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedLastMileAsync(
        DeliveryDbContext dbContext,
        DateTime now,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var vehiculos = new[]
        {
            new Vehiculo { Id = VehiculoUnoId, Placa = "ABC-123", MarcaModelo = "Toyota Hilux", CapacidadKg = 1200, CapacidadVolumenM3 = 6, Estado = EstadoVehiculo.Disponible, Activo = true },
            new Vehiculo { Id = VehiculoDosId, Placa = "BXD-456", MarcaModelo = "Nissan Urvan", CapacidadKg = 900, CapacidadVolumenM3 = 8, Estado = EstadoVehiculo.EnRuta, Activo = true },
            new Vehiculo { Id = VehiculoTresId, Placa = "CZZ-789", MarcaModelo = "Honda CG 150", CapacidadKg = 120, CapacidadVolumenM3 = 0.8m, Estado = EstadoVehiculo.Mantenimiento, Activo = true }
        };

        var vehiculoIds = vehiculos.Select(vehiculo => vehiculo.Id).ToList();
        var existingVehiculoIds = await dbContext.Vehiculos
            .Where(vehiculo => vehiculoIds.Contains(vehiculo.Id))
            .Select(vehiculo => vehiculo.Id)
            .ToListAsync(cancellationToken);
        dbContext.Vehiculos.AddRange(vehiculos.Where(vehiculo => !existingVehiculoIds.Contains(vehiculo.Id)));

        var ordenUno = Orden(6601, 401, "Violeta Rojas", "Lurín", 12, 0.6m);
        var ordenDos = Orden(6602, 402, "Rosa Núñez", "Lurín", 18, 1.1m);
        var ordenTres = Orden(6603, 403, "Mario Díaz", "Pachacámac", 25, 1.8m);
        var ordenCuatro = Orden(6604, 404, "Lucía Vargas", "Pachacámac", 16, 0.9m);
        var ordenCinco = Orden(6605, 405, "Carlos Soto", "Lurín", 22, 1.4m);
        var ordenSeis = Orden(6606, 406, "Ana Flores", "Lurín", 14, 0.7m);
        var ordenSiete = Orden(6607, 407, "Jorge Pérez", "Pachacámac", 10, 0.5m);
        var ordenOcho = Orden(6608, 408, "María Ruiz", "Lurín", 20, 1.2m);

        var rutaUno = new RutaDespacho
        {
            Id = RutaUnoId,
            CodigoRuta = $"RT-{today:yyyyMMdd}-01",
            VehiculoId = VehiculoUnoId,
            RepartidorId = CarlosId,
            FechaDespacho = today,
            ZonaDestino = "Lurín",
            EstadoRuta = EstadoRuta.Completada,
            PesoTotalAsignadoKg = 30,
            VolumenTotalAsignadoM3 = 1.7m
        };
        var rutaDos = new RutaDespacho
        {
            Id = RutaDosId,
            CodigoRuta = $"RT-{today:yyyyMMdd}-02",
            VehiculoId = VehiculoDosId,
            RepartidorId = RosaId,
            FechaDespacho = today,
            ZonaDestino = "Pachacámac",
            EstadoRuta = EstadoRuta.EnCurso,
            PesoTotalAsignadoKg = 41,
            VolumenTotalAsignadoM3 = 2.7m
        };
        var rutaTres = new RutaDespacho
        {
            Id = RutaTresId,
            CodigoRuta = $"RT-{today.AddDays(1):yyyyMMdd}-01",
            VehiculoId = VehiculoUnoId,
            RepartidorId = JorgeId,
            FechaDespacho = today.AddDays(1),
            ZonaDestino = "Lurín",
            EstadoRuta = EstadoRuta.Planificada,
            PesoTotalAsignadoKg = 36,
            VolumenTotalAsignadoM3 = 2.1m
        };

        Asignar(rutaUno, ordenUno, 1, EstadoOrdenDespacho.Entregado);
        Asignar(rutaUno, ordenDos, 2, EstadoOrdenDespacho.Entregado);

        Asignar(rutaDos, ordenTres, 1, EstadoOrdenDespacho.EnTransito);
        Asignar(rutaDos, ordenCuatro, 2, EstadoOrdenDespacho.Programado);

        Asignar(rutaTres, ordenCinco, 1, EstadoOrdenDespacho.Programado);
        Asignar(rutaTres, ordenSeis, 2, EstadoOrdenDespacho.Programado);

        ordenOcho.Estado = EstadoOrdenDespacho.Fallido;
        ordenOcho.MotivoFallo = "Cliente ausente en dos visitas.";
        Asignar(rutaTres, ordenOcho, 3, EstadoOrdenDespacho.Fallido);
        rutaTres.PesoTotalAsignadoKg += ordenOcho.PesoKg;
        rutaTres.VolumenTotalAsignadoM3 += ordenOcho.VolumenM3;

        var rutas = new[] { rutaUno, rutaDos, rutaTres };
        var rutaIds = rutas.Select(ruta => ruta.Id).ToList();
        var existingRutaIds = await dbContext.RutasDespacho
            .Where(ruta => rutaIds.Contains(ruta.Id))
            .Select(ruta => ruta.Id)
            .ToListAsync(cancellationToken);
        dbContext.RutasDespacho.AddRange(rutas.Where(ruta => !existingRutaIds.Contains(ruta.Id)));

        var ordenes = new[] { ordenUno, ordenDos, ordenTres, ordenCuatro, ordenCinco, ordenSeis, ordenSiete, ordenOcho };
        var ordenIds = ordenes.Select(orden => orden.Id).ToList();
        var existingOrdenes = await dbContext.OrdenesDespacho
            .Where(orden => ordenIds.Contains(orden.Id))
            .ToListAsync(cancellationToken);
        var existingOrdenIds = existingOrdenes.Select(orden => orden.Id).ToList();

        foreach (var demo in ordenes)
        {
            var actual = existingOrdenes.FirstOrDefault(orden => orden.Id == demo.Id);
            if (actual is not null)
            {
                actual.VentaId = demo.VentaId;
            }
        }

        dbContext.OrdenesDespacho.AddRange(ordenes.Where(orden => !existingOrdenIds.Contains(orden.Id)));

        var pruebas = new[]
        {
            PruebaEntrega.Crear(ordenUno.Id, "aGVsbG8=", $"/api/delivery/files/deliveries/pod/photos/{ordenUno.Id}.jpg", -12.2815, -76.7902, now.AddHours(-6), $"/api/delivery/files/deliveries/pod/constancias/POD-{ordenUno.Id:N}.pdf", "Entregado al cliente."),
            PruebaEntrega.Crear(ordenDos.Id, "aGVsbG8=", $"/api/delivery/files/deliveries/pod/photos/{ordenDos.Id}.jpg", -12.2834, -76.7881, now.AddHours(-4), $"/api/delivery/files/deliveries/pod/constancias/POD-{ordenDos.Id:N}.pdf", null)
        };
        var pruebaOrdenIds = pruebas.Select(prueba => prueba.OrdenDespachoId).ToList();
        var existingPruebaOrdenIds = await dbContext.PruebasEntrega
            .Where(prueba => pruebaOrdenIds.Contains(prueba.OrdenDespachoId))
            .Select(prueba => prueba.OrdenDespachoId)
            .ToListAsync(cancellationToken);
        dbContext.PruebasEntrega.AddRange(
            pruebas.Where(prueba => !existingPruebaOrdenIds.Contains(prueba.OrdenDespachoId)));

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static OrdenDespacho Orden(int sufijo, int ventaSufijo, string cliente, string distrito, decimal peso, decimal volumen) =>
        new()
        {
            Id = Guid.Parse($"66666666-6666-6666-6666-66666666{sufijo:0000}"),
            VentaId = Sale(ventaSufijo),
            ClienteNombre = cliente,
            ClienteTelefono = $"+51990{sufijo:00000}",
            DireccionEntrega = $"Av. Los Jardines {sufijo}, {distrito}",
            Distrito = distrito,
            ReferenciaUbicacion = "Casa con jardín frontal",
            PesoKg = peso,
            VolumenM3 = volumen,
            Estado = EstadoOrdenDespacho.PendienteConsolidacion
        };

    private static void Asignar(
        RutaDespacho ruta,
        OrdenDespacho orden,
        int secuencia,
        EstadoOrdenDespacho estado)
    {
        // SoloFK: el repositorio carga Ordenes con Include al consultar rutas,
        // así que no necesitamos populate la navegación durante el seed.
        orden.RutaDespachoId = ruta.Id;
        orden.OrdenSecuencia = secuencia;
        orden.Estado = estado;
    }

    private static Guid Id(int sufijo) =>
        Guid.Parse($"22222222-2222-2222-2222-22222222{sufijo:0000}");

    // ID real de commercial.sales (OD-0001..OD-0023), no GUID ficticio.
    private static Guid Sale(int sufijo) =>
        Guid.Parse($"77777777-7777-7777-7777-77777777{sufijo:0000}");
}
