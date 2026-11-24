using Microsoft.EntityFrameworkCore;
using MsServices.Domain.Entities;
using MsServices.Domain.Enums;

namespace MsServices.Infrastructure.Persistence;

/// <summary>Datos base del catálogo comercial y la agenda del módulo de servicios.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(ServicesDbContext db, CancellationToken cancellationToken = default)
    {
        var ahora = DateTime.UtcNow;

        var servicios = new[]
        {
            ServicioCatalogo.Crear(
                "Diseño de Paisajismo Integral",
                "Diseño 2D/3D, selección de especies, preparación de suelo e instalación de jardín con riego tecnificado.",
                CategoriaServicio.Paisajismo,
                4800m,
                "https://images.unsplash.com/photo-1558904541-efa843a96f01?auto=format&fit=crop&w=1200&q=80"),
            ServicioCatalogo.Crear(
                "Mantenimiento de Jardines",
                "Visitas periódicas de poda, fertilización, deshierbe e inspección técnica por jardineros certificados.",
                CategoriaServicio.Mantenimiento,
                280m,
                "https://images.unsplash.com/photo-1416879595882-3373a0480b5b?auto=format&fit=crop&w=1200&q=80"),
            ServicioCatalogo.Crear(
                "Control Integrado de Plagas",
                "Diagnóstico fitosanitario y tratamiento ecológico contra pulgones, cochinillas y hongos.",
                CategoriaServicio.ControlPlagas,
                650m,
                "https://images.unsplash.com/photo-1585320806297-9794b3e4eeae?auto=format&fit=crop&w=1200&q=80"),
            ServicioCatalogo.Crear(
                "Instalación de Riego Tecnificado",
                "Diseño e instalación de sistemas de riego por goteo y aspersión con programador automático.",
                CategoriaServicio.Paisajismo,
                3200m,
                "https://images.unsplash.com/photo-1563514227147-6d2ff665a6a0?auto=format&fit=crop&w=1200&q=80"),
            ServicioCatalogo.Crear(
                "Poda de Árboles y Palmeras",
                "Poda de formación y saneamiento con personal certificado en trabajos de altura y retiro de residuos.",
                CategoriaServicio.Mantenimiento,
                480m,
                "https://images.unsplash.com/photo-1598902108854-10e335adac99?auto=format&fit=crop&w=1200&q=80"),
            ServicioCatalogo.Crear(
                "Fertilización y Abonado",
                "Aplicación de abonos orgánicos y minerales según análisis de suelo, con plan de nutrición mensual.",
                CategoriaServicio.Mantenimiento,
                220m,
                "https://images.unsplash.com/photo-1585320806297-9794b3e4eeae?auto=format&fit=crop&w=1200&q=80"),
            ServicioCatalogo.Crear(
                "Fumigación contra Hormigas y Cucarachas",
                "Control de plagas urbanas con productos autorizados y garantía de servicio por 30 días.",
                CategoriaServicio.ControlPlagas,
                380m,
                "https://images.unsplash.com/photo-1416879595882-3373a0480b5b?auto=format&fit=crop&w=1200&q=80"),
            ServicioCatalogo.Crear(
                "Diseño de Jardín Vertical",
                "Muros verdes modulares con riego automatizado, sustrato técnico e iluminación de acento.",
                CategoriaServicio.Paisajismo,
                2600m,
                "https://images.unsplash.com/photo-1524247108137-732e0f642303?auto=format&fit=crop&w=1200&q=80")
        };

        // Upsert por nombre: repara imágenes rotas en BD ya sembradas y añade
        // servicios nuevos sin duplicar ni reiniciar el catálogo.
        var nombres = servicios.Select(servicio => servicio.Nombre).ToList();
        var existentes = await db.ServiciosCatalogo
            .Where(servicio => nombres.Contains(servicio.Nombre))
            .ToDictionaryAsync(servicio => servicio.Nombre, cancellationToken);

        foreach (var servicio in servicios)
        {
            if (existentes.TryGetValue(servicio.Nombre, out var actual))
            {
                if (!string.Equals(actual.ImagenUrl, servicio.ImagenUrl, StringComparison.Ordinal))
                {
                    actual.ActualizarImagen(servicio.ImagenUrl);
                }
            }
            else
            {
                await db.ServiciosCatalogo.AddAsync(servicio, cancellationToken);
            }
        }

        await SeedCitasAsync(db, ahora, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Citas demo relativas al mes actual para que la agenda no nazca vacía.</summary>
    private static async Task SeedCitasAsync(
        ServicesDbContext db,
        DateTime ahora,
        CancellationToken cancellationToken)
    {
        var inicioMes = new DateTime(ahora.Year, ahora.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var finMes = inicioMes.AddMonths(1);

        // Se siembra una vez por mes: la agenda sigue teniendo datos de ejemplo
        // en meses futuros sin duplicar las citas del mes ya sembrado.
        if (await db.CitasMantenimiento.AnyAsync(
                cita => cita.FechaInicio >= inicioMes && cita.FechaInicio < finMes,
                cancellationToken))
            return;

        DateTime EnDia(int dia, int hora) => inicioMes.AddDays(dia - 1).AddHours(hora);

        var clienteA = Guid.Parse("11111111-1111-4111-8111-111111111111");
        var clienteB = Guid.Parse("22222222-2222-4222-8222-222222222222");
        var jardineroA = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa");
        var jardineroB = Guid.Parse("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb");

        var citas = new[]
        {
            CitaMantenimiento.Crear(clienteA, null, jardineroA, TipoServicioMantenimiento.Poda,
                EnDia(4, 9), EnDia(4, 11), "Av. Lurín 123, Distrito de Lurín", EstadoPagoCita.Pagado, ahora),
            CitaMantenimiento.Crear(clienteB, null, jardineroB, TipoServicioMantenimiento.Fertilizacion,
                EnDia(9, 14), EnDia(9, 16), "Calle Las Flores 456, Lurín", EstadoPagoCita.Pendiente, ahora),
            CitaMantenimiento.Crear(clienteA, null, jardineroA, TipoServicioMantenimiento.Deshierbe,
                EnDia(15, 8), EnDia(15, 10), "Av. Lurín 123, Distrito de Lurín", EstadoPagoCita.Pendiente, ahora),
            CitaMantenimiento.Crear(clienteB, null, jardineroB, TipoServicioMantenimiento.InspeccionTecnica,
                EnDia(21, 10), EnDia(21, 12), "Calle Las Flores 456, Lurín", EstadoPagoCita.Pagado, ahora)
        };

        // Las citas pasadas se marcan completadas para que el resumen muestre KPIs reales.
        foreach (var cita in citas.Where(cita => cita.FechaFin < ahora))
        {
            cita.ActualizarEstado(EstadoCita.Completada, null, "Visita ejecutada y registrada en campo.", ahora);
        }

        await db.CitasMantenimiento.AddRangeAsync(citas, cancellationToken);
    }
}
