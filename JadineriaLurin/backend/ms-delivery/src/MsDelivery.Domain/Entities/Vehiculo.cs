using MsDelivery.Domain.Enums;
using MsDelivery.Domain.Exceptions;

namespace MsDelivery.Domain.Entities;

/// <summary>Aggregate root de la flota vehicular.</summary>
public class Vehiculo
{
    public Guid Id { get; set; }
    public string Placa { get; set; } = null!;
    public string MarcaModelo { get; set; } = null!;
    public decimal CapacidadKg { get; set; }
    public decimal CapacidadVolumenM3 { get; set; }
    public EstadoVehiculo Estado { get; set; } = EstadoVehiculo.Disponible;
    public bool Activo { get; set; } = true;

    public ICollection<RutaDespacho> Rutas { get; set; } = new List<RutaDespacho>();

    /// <summary>
    /// Regla de negocio: la carga acumulada no puede superar la capacidad física
    /// del vehículo, ni en peso ni en volumen.
    /// </summary>
    public bool ValidarCapacidad(decimal pesoTotal, decimal volumenTotal) =>
        pesoTotal >= 0 &&
        volumenTotal >= 0 &&
        pesoTotal <= CapacidadKg &&
        volumenTotal <= CapacidadVolumenM3;

    public decimal CalcularExcesoPeso(decimal pesoTotal) => Math.Max(0, pesoTotal - CapacidadKg);

    public decimal CalcularExcesoVolumen(decimal volumenTotal) => Math.Max(0, volumenTotal - CapacidadVolumenM3);

    public void ValidarCapacidadOExcepcion(decimal pesoTotal, decimal volumenTotal)
    {
        if (ValidarCapacidad(pesoTotal, volumenTotal))
            return;

        throw new CapacidadExcedidaException(
            Placa, pesoTotal, CapacidadKg, volumenTotal, CapacidadVolumenM3);
    }

    public void AsignarRuta()
    {
        if (!Activo)
            throw new DomainException($"El vehículo '{Placa}' está inactivo y no puede ser asignado.");

        if (Estado == EstadoVehiculo.Mantenimiento)
            throw new DomainException($"El vehículo '{Placa}' está en mantenimiento y no puede ser asignado.");

        Estado = EstadoVehiculo.EnRuta;
    }

    public void LiberarRuta() => Estado = EstadoVehiculo.Disponible;

    public void EnviarAMantenimiento() => Estado = EstadoVehiculo.Mantenimiento;

    public void ValidarDatos()
    {
        if (string.IsNullOrWhiteSpace(Placa))
            throw new DomainException("La placa del vehículo es obligatoria.");

        if (string.IsNullOrWhiteSpace(MarcaModelo))
            throw new DomainException("La marca/modelo del vehículo es obligatoria.");

        if (CapacidadKg <= 0 || CapacidadVolumenM3 <= 0)
            throw new DomainException("La capacidad en peso y volumen debe ser mayor que cero.");
    }
}
