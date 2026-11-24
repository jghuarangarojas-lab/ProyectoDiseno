using MsDelivery.Domain.Enums;

namespace MsDelivery.Domain.Exceptions;

public sealed class VehiculoNotFoundException : DomainException
{
    public VehiculoNotFoundException(Guid id)
        : base($"No se encontró el vehículo '{id}'.") => Id = id;

    public Guid Id { get; }
}

public sealed class RutaDespachoNotFoundException : DomainException
{
    public RutaDespachoNotFoundException(Guid id)
        : base($"No se encontró la ruta de despacho '{id}'.") => Id = id;

    public Guid Id { get; }
}

public sealed class OrdenDespachoNotFoundException : DomainException
{
    public OrdenDespachoNotFoundException(Guid id)
        : base($"No se encontró la orden de despacho '{id}'.") => Id = id;

    public Guid Id { get; }
}

public sealed class CapacidadExcedidaException : DomainException
{
    public CapacidadExcedidaException(
        string placa,
        decimal pesoTotal,
        decimal capacidadKg,
        decimal volumenTotal,
        decimal capacidadVolumenM3)
        : base($"El vehículo '{placa}' excede su capacidad: " +
               $"peso {pesoTotal:0.###} kg / {capacidadKg:0.###} kg (exceso {Math.Max(0, pesoTotal - capacidadKg):0.###} kg), " +
               $"volumen {volumenTotal:0.###} m³ / {capacidadVolumenM3:0.###} m³ (exceso {Math.Max(0, volumenTotal - capacidadVolumenM3):0.###} m³).")
    {
        Placa = placa;
        ExcesoPesoKg = Math.Max(0, pesoTotal - capacidadKg);
        ExcesoVolumenM3 = Math.Max(0, volumenTotal - capacidadVolumenM3);
    }

    public string Placa { get; }
    public decimal ExcesoPesoKg { get; }
    public decimal ExcesoVolumenM3 { get; }
}

public sealed class EstadoOrdenInvalidoException : DomainException
{
    public EstadoOrdenInvalidoException(EstadoOrdenDespacho actual, EstadoOrdenDespacho esperado)
        : base($"La orden está en estado {actual.ToCode()} pero se esperaba {esperado.ToCode()} para esta operación.")
    {
        EstadoActual = actual;
        EstadoEsperado = esperado;
    }

    public EstadoOrdenDespacho EstadoActual { get; }
    public EstadoOrdenDespacho EstadoEsperado { get; }
}

public sealed class ConflictoDominioException : DomainException
{
    public ConflictoDominioException(string mensaje) : base(mensaje)
    {
    }
}

public sealed class PruebaEntregaIncompletaException : DomainException
{
    public PruebaEntregaIncompletaException(string detalle)
        : base($"Prueba de entrega incompleta: {detalle}")
    {
    }
}

public sealed class CoordenadasInvalidasException : DomainException
{
    public CoordenadasInvalidasException(double latitud, double longitud)
        : base($"Coordenadas GPS inválidas: latitud {latitud}, longitud {longitud}. " +
               "Se requiere latitud entre -90 y 90 y longitud entre -180 y 180.")
    {
    }
}
