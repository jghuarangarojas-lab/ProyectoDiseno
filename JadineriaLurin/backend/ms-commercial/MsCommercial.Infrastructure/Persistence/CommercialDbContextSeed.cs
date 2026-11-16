using Microsoft.EntityFrameworkCore;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Infrastructure.Persistence;

public static class CommercialDbContextSeed
{
    /// <summary>Registra las series SUNAT B001 (boleta) y F001 (factura) si no existen.</summary>
    public static async Task SeedAsync(CommercialDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var series = new[] { TipoComprobanteExtensions.SerieBoleta, TipoComprobanteExtensions.SerieFactura };

        foreach (var serie in series)
        {
            var exists = await dbContext.SerieCorrelativos
                .AnyAsync(item => item.Serie == serie, cancellationToken);

            if (exists)
                continue;

            await dbContext.SerieCorrelativos.AddAsync(SerieCorrelativo.Crear(serie), cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
