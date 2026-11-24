using MsInventory.Domain.Enums;
using MsInventory.Domain.Exceptions;

namespace MsInventory.Domain.Entities;

/// <summary>Raíz de agregado de un lote biológico ubicado físicamente en el vivero.</summary>
public class LoteCultivo
{
    public Guid Id { get; set; }
    public string CodigoLote { get; set; } = null!;
    public Guid EspecieId { get; set; }
    public int CantidadInicial { get; set; }
    public int CantidadActual { get; set; }
    public DateOnly FechaSiembra { get; set; }
    public DateOnly FechaVencimiento { get; set; }
    public EstadoLote Estado { get; set; }
    public string Sector { get; set; } = null!;
    public string NaveInvernadero { get; set; } = null!;
    public string MesaBancal { get; set; } = null!;

    public EspecieVegetal? Especie { get; set; }
    public ICollection<RegistroMerma> RegistrosMerma { get; set; } = new List<RegistroMerma>();

    public int DiasParaVencimiento(DateOnly? fechaReferencia = null) =>
        FechaVencimiento.DayNumber - (fechaReferencia ?? DateOnly.FromDateTime(DateTime.UtcNow)).DayNumber;

    public NivelAlertaVencimiento ObtenerNivelAlerta(int diasUmbral = 15, DateOnly? fechaReferencia = null)
    {
        var dias = DiasParaVencimiento(fechaReferencia);
        if (dias < 0)
            return NivelAlertaVencimiento.Vencido;
        return dias <= diasUmbral ? NivelAlertaVencimiento.PorVencer : NivelAlertaVencimiento.Normal;
    }

    public static LoteCultivo Crear(
        string codigoLote,
        Guid especieId,
        int cantidadInicial,
        DateOnly fechaSiembra,
        DateOnly fechaVencimiento,
        EstadoLote estado,
        string sector,
        string naveInvernadero,
        string mesaBancal)
    {
        if (string.IsNullOrWhiteSpace(codigoLote))
            throw new DomainException("El código de lote es obligatorio.");
        if (especieId == Guid.Empty)
            throw new DomainException("La especie del lote es obligatoria.");
        if (cantidadInicial <= 0)
            throw new DomainException("La cantidad inicial debe ser mayor a cero.");
        if (fechaVencimiento < fechaSiembra)
            throw new DomainException("La fecha de vencimiento no puede ser anterior a la siembra.");
        if (fechaVencimiento < DateOnly.FromDateTime(DateTime.UtcNow) && estado == EstadoLote.DisponibleVenta)
            throw new DomainException("No se puede crear un lote vencido como disponible para venta.");
        if (string.IsNullOrWhiteSpace(sector) || string.IsNullOrWhiteSpace(naveInvernadero) || string.IsNullOrWhiteSpace(mesaBancal))
            throw new DomainException("La ubicación física (sector, nave y mesa/bancal) es obligatoria.");

        return new LoteCultivo
        {
            Id = Guid.NewGuid(),
            CodigoLote = codigoLote.Trim(),
            EspecieId = especieId,
            CantidadInicial = cantidadInicial,
            CantidadActual = cantidadInicial,
            FechaSiembra = fechaSiembra,
            FechaVencimiento = fechaVencimiento,
            Estado = estado,
            Sector = sector.Trim(),
            NaveInvernadero = naveInvernadero.Trim(),
            MesaBancal = mesaBancal.Trim()
        };
    }

    /// <summary>
    /// Descuenta stock de venta validando disponibilidad, estado y fecha de vencimiento.
    /// Si agota el lote, cambia automáticamente a <see cref="EstadoLote.Agotado"/>.
    /// </summary>
    public void DescontarStock(int cantidad)
    {
        if (cantidad <= 0)
            throw new DomainException("La cantidad a descontar debe ser mayor a cero.");

        if (Estado != EstadoLote.DisponibleVenta)
            throw new DomainException(
                $"El lote '{CodigoLote}' no está disponible para venta (estado actual: {Estado}).");

        if (FechaVencimiento < DateOnly.FromDateTime(DateTime.UtcNow))
            throw new DomainException($"El lote '{CodigoLote}' está vencido y no puede venderse.");

        if (CantidadActual < cantidad)
            throw new DomainException(
                $"Stock insuficiente en el lote '{CodigoLote}': se solicitaron {cantidad} y hay {CantidadActual}.");

        CantidadActual -= cantidad;
        if (CantidadActual == 0)
            Estado = EstadoLote.Agotado;
    }

    /// <summary>Baja de inventario vivo por merma; no requiere estado de venta.</summary>
    public void RegistrarMerma(int cantidadAfectada)
    {
        if (cantidadAfectada <= 0)
            throw new DomainException("La cantidad afectada por la merma debe ser mayor a cero.");
        if (cantidadAfectada > CantidadActual)
            throw new DomainException(
                $"La merma ({cantidadAfectada}) supera el stock actual del lote '{CodigoLote}' ({CantidadActual}).");

        CantidadActual -= cantidadAfectada;
        if (CantidadActual == 0)
            Estado = EstadoLote.Agotado;
    }

    public void ReintegrarStock(int cantidad)
    {
        if (cantidad <= 0)
            throw new DomainException("La cantidad a reintegrar debe ser mayor a cero.");

        CantidadActual += cantidad;
        if (Estado == EstadoLote.Agotado)
            Estado = EstadoLote.DisponibleVenta;
    }

    public void ActualizarEstadoYUbicacion(EstadoLote? estado, string? sector, string? naveInvernadero, string? mesaBancal)
    {
        if (estado.HasValue)
            Estado = estado.Value;
        if (!string.IsNullOrWhiteSpace(sector))
            Sector = sector.Trim();
        if (!string.IsNullOrWhiteSpace(naveInvernadero))
            NaveInvernadero = naveInvernadero.Trim();
        if (!string.IsNullOrWhiteSpace(mesaBancal))
            MesaBancal = mesaBancal.Trim();
    }
}
