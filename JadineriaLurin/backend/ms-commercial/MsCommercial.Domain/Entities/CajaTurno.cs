using MsCommercial.Domain.Enums;
using MsCommercial.Domain.Exceptions;

namespace MsCommercial.Domain.Entities;

public class CajaTurno
{
    public Guid Id { get; private set; }
    public Guid CajeroId { get; private set; }
    public DateTime FechaApertura { get; private set; }
    public DateTime? FechaCierre { get; private set; }
    public decimal MontoInicial { get; private set; }
    public decimal TotalVentasEfectivo { get; private set; }
    public decimal TotalVentasDigital { get; private set; }
    public decimal? MontoFinalReal { get; private set; }
    public EstadoCaja Estado { get; private set; }

    private CajaTurno()
    {
    }

    public bool EstaAbierta => Estado == EstadoCaja.Abierta;

    public decimal TotalVentas => TotalVentasEfectivo + TotalVentasDigital;

    /// <summary>Efectivo que debería haber físicamente en la caja al cerrar.</summary>
    public decimal MontoEsperadoEfectivo => MontoInicial + TotalVentasEfectivo;

    public decimal? Diferencia => MontoFinalReal.HasValue
        ? Math.Round(MontoFinalReal.Value - MontoEsperadoEfectivo, 2, MidpointRounding.AwayFromZero)
        : null;

    public static CajaTurno Abrir(Guid cajeroId, decimal montoInicial, DateTime? fechaApertura = null)
    {
        if (cajeroId == Guid.Empty)
            throw new CommercialDomainException("El identificador del cajero es obligatorio.");

        if (montoInicial < 0m)
            throw new CommercialDomainException("El monto inicial de caja no puede ser negativo.");

        return new CajaTurno
        {
            Id = Guid.NewGuid(),
            CajeroId = cajeroId,
            FechaApertura = (fechaApertura ?? DateTime.UtcNow).ToUniversalTime(),
            MontoInicial = Math.Round(montoInicial, 2, MidpointRounding.AwayFromZero),
            TotalVentasEfectivo = 0m,
            TotalVentasDigital = 0m,
            Estado = EstadoCaja.Abierta
        };
    }

    public void RegistrarVenta(MedioPago medioPago, decimal total)
    {
        if (!EstaAbierta)
            throw new CajaNoAbiertaException(CajeroId);

        if (total <= 0m)
            throw new CommercialDomainException("El total de la venta debe ser mayor a cero.");

        if (medioPago == MedioPago.Efectivo)
            TotalVentasEfectivo += total;
        else
            TotalVentasDigital += total;
    }

    public void Cerrar(decimal montoFinalReal, DateTime? fechaCierre = null)
    {
        if (Estado == EstadoCaja.Cerrada)
            throw new CommercialDomainException("La caja ya está cerrada.");

        if (montoFinalReal < 0m)
            throw new CommercialDomainException("El monto final real no puede ser negativo.");

        Estado = EstadoCaja.Cerrada;
        MontoFinalReal = Math.Round(montoFinalReal, 2, MidpointRounding.AwayFromZero);
        FechaCierre = (fechaCierre ?? DateTime.UtcNow).ToUniversalTime();
    }
}
