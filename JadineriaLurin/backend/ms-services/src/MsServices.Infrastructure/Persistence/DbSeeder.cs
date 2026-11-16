using Microsoft.EntityFrameworkCore;
using MsServices.Domain.Entities;
using MsServices.Domain.Enums;

namespace MsServices.Infrastructure.Persistence;

/// <summary>Datos base del catálogo comercial del módulo de servicios.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(ServicesDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.ServiciosCatalogo.AnyAsync(cancellationToken))
            return;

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
                "https://images.unsplash.com/photo-1599685315640-6b6c8b7e3f0a?auto=format&fit=crop&w=1200&q=80"),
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
                "https://images.unsplash.com/photo-1632935190508-8b3b0e1e5b0e?auto=format&fit=crop&w=1200&q=80"),
            ServicioCatalogo.Crear(
                "Diseño de Jardín Vertical",
                "Muros verdes modulares con riego automatizado, sustrato técnico e iluminación de acento.",
                CategoriaServicio.Paisajismo,
                2600m,
                "https://images.unsplash.com/photo-1524247108137-732e0f642303?auto=format&fit=crop&w=1200&q=80")
        };

        await db.ServiciosCatalogo.AddRangeAsync(servicios, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}
