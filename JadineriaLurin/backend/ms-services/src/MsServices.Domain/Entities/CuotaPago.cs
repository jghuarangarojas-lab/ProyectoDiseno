using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;

namespace MsServices.Domain.Entities;

/// <summary>Cuota personalizada definida manualmente por el administrador.</summary>
public class CuotaPago
{
    public Guid Id { get; private set; }
    public Guid ProyectoId { get; private set; }
    public int NumeroCuota { get; private set; }
    public string Concepto { get; private set; } = null!;
    public decimal Monto { get; private set; }
    public DateOnly FechaVencimiento { get; private set; }
    public EstadoPago EstadoPago { get; private set; } = EstadoPago.Pendiente;
    public DateTime? FechaPago { get; private set; }
    public ProyectoPaisajismo? Proyecto { get; private set; }

    private CuotaPago()
    {
    }

    public static CuotaPago Crear(
        Guid proyectoId,
        int numeroCuota,
        string concepto,
        decimal monto,
        DateOnly fechaVencimiento)
    {
        if (proyectoId == Guid.Empty)
            throw new DomainException("La cuota debe pertenecer a un proyecto.");

        if (numeroCuota <= 0)
            throw new DomainException("El número de cuota debe ser mayor a cero.");

        if (string.IsNullOrWhiteSpace(concepto))
            throw new DomainException("El concepto de la cuota es obligatorio.");

        if (monto <= 0)
            throw new DomainException("El monto de la cuota debe ser mayor a cero.");

        if (fechaVencimiento == default)
            throw new DomainException("La fecha de vencimiento de la cuota es obligatoria.");

        return new CuotaPago
        {
            Id = Guid.NewGuid(),
            ProyectoId = proyectoId,
            NumeroCuota = numeroCuota,
            Concepto = concepto.Trim(),
            Monto = decimal.Round(monto, 2, MidpointRounding.AwayFromZero),
            FechaVencimiento = fechaVencimiento,
            EstadoPago = EstadoPago.Pendiente
        };
    }

    public void MarcarPagada(DateTime fechaPago)
    {
        if (EstadoPago == EstadoPago.Pagado)
            throw new DomainException($"La cuota N° {NumeroCuota} ya fue pagada.");

        EstadoPago = EstadoPago.Pagado;
        FechaPago = fechaPago;
    }

    public void ActualizarVencimiento(DateOnly hoy)
    {
        if (EstadoPago == EstadoPago.Pendiente && FechaVencimiento < hoy)
            EstadoPago = EstadoPago.Vencido;
    }
}
