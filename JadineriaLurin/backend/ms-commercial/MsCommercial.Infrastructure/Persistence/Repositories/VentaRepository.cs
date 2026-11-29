using Microsoft.EntityFrameworkCore;
using MsCommercial.Application.DTOs;
using MsCommercial.Application.Interfaces.Repositories;
using MsCommercial.Domain.Entities;
using MsCommercial.Domain.Enums;

namespace MsCommercial.Infrastructure.Persistence.Repositories;

public sealed class VentaRepository : IVentaRepository
{
    private readonly CommercialDbContext _dbContext;

    public VentaRepository(CommercialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Venta venta, CancellationToken cancellationToken = default) =>
        await _dbContext.Ventas.AddAsync(venta, cancellationToken);

    public Task<Venta?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Ventas
            .Include(venta => venta.Detalles)
            .Include(venta => venta.Comprobante)
            .FirstOrDefaultAsync(venta => venta.Id == id, cancellationToken);

    public Task<Venta?> GetByCodigoAsync(string codigoVenta, CancellationToken cancellationToken = default) =>
        // Sin tracking: tras un rollback el DbContext todavía rastrea la venta
        // perdedora como Added y el identity map devolvería la fila equivocada.
        _dbContext.Ventas
            .AsNoTracking()
            .Include(venta => venta.Detalles)
            .Include(venta => venta.Comprobante)
            .FirstOrDefaultAsync(
                venta => venta.CodigoVenta == codigoVenta,
                cancellationToken);

    public async Task<IReadOnlyList<Venta>> QueryAsync(VentaQuery query, CancellationToken cancellationToken = default)
    {
        var ventas = _dbContext.Ventas
            .AsNoTracking()
            .Include(venta => venta.Comprobante)
            .AsQueryable();

        if (query.FechaInicio.HasValue)
        {
            var desde = query.FechaInicio.Value.ToUniversalTime();
            ventas = ventas.Where(venta => venta.FechaVenta >= desde);
        }

        if (query.FechaFin.HasValue)
        {
            // sold_at es timestamp with time zone: ambos límites deben ir en UTC
            // para que el filtro de fechas del Historial no omita ventas del día.
            var hasta = query.FechaFin.Value.Date.AddDays(1).AddTicks(-1).ToUniversalTime();
            ventas = ventas.Where(venta => venta.FechaVenta <= hasta);
        }

        if (!string.IsNullOrWhiteSpace(query.TipoComprobante))
        {
            var tipo = TipoComprobanteExtensions.FromCode(query.TipoComprobante);
            ventas = ventas.Where(venta => venta.Comprobante != null && venta.Comprobante.Tipo == tipo);
        }

        if (!string.IsNullOrWhiteSpace(query.EstadoSunat))
        {
            var estado = EstadoSunatExtensions.FromCode(query.EstadoSunat);
            ventas = ventas.Where(venta => venta.Comprobante != null && venta.Comprobante.EstadoSunat == estado);
        }

        return await ventas
            .OrderByDescending(venta => venta.FechaVenta)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
