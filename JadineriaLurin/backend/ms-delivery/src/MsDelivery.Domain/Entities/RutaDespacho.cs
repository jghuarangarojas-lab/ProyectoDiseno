using MsDelivery.Domain.Enums;
using MsDelivery.Domain.Exceptions;

namespace MsDelivery.Domain.Entities;

/// <summary>Aggregate root de una ruta de despacho (consolidación por peso y volumen).</summary>
public class RutaDespacho
{
    public Guid Id { get; set; }
    public string CodigoRuta { get; set; } = null!;
    public Guid VehiculoId { get; set; }
    public Vehiculo? Vehiculo { get; set; }
    public Guid RepartidorId { get; set; }
    public DateOnly FechaDespacho { get; set; }
    public string ZonaDestino { get; set; } = null!;
    public decimal PesoTotalAsignadoKg { get; set; }
    public decimal VolumenTotalAsignadoM3 { get; set; }
    public EstadoRuta EstadoRuta { get; set; } = EstadoRuta.Planificada;

    public ICollection<OrdenDespacho> Ordenes { get; set; } = new List<OrdenDespacho>();

    /// <summary>
    /// Consolida una orden en la ruta recalculando la carga acumulada. Lanza una
    /// excepción de dominio cuando el peso o el volumen exceden la capacidad del
    /// vehículo asignado.
    /// </summary>
    public void AgregarOrden(OrdenDespacho orden, Vehiculo vehiculo)
    {
        ArgumentNullException.ThrowIfNull(orden);
        ArgumentNullException.ThrowIfNull(vehiculo);

        if (vehiculo.Id != VehiculoId)
            throw new DomainException("El vehículo recibido no coincide con el asignado a la ruta.");

        if (Ordenes.Any(o => o.Id == orden.Id))
            throw new DomainException($"La orden '{orden.Id}' ya pertenece a esta ruta.");

        var pesoTotal = PesoTotalAsignadoKg + orden.PesoKg;
        var volumenTotal = VolumenTotalAsignadoM3 + orden.VolumenM3;

        // Regla de consolidación: validar capacidad física antes de asignar.
        vehiculo.ValidarCapacidadOExcepcion(pesoTotal, volumenTotal);

        var secuencia = Ordenes.Count == 0 ? 1 : Ordenes.Max(o => o.OrdenSecuencia) + 1;
        orden.AsignarARuta(Id, secuencia);
        Ordenes.Add(orden);

        PesoTotalAsignadoKg = pesoTotal;
        VolumenTotalAsignadoM3 = volumenTotal;
    }

    public void Iniciar()
    {
        if (EstadoRuta != EstadoRuta.Planificada)
            throw new DomainException($"La ruta está en estado {EstadoRutaExtensions.ToCode(EstadoRuta)} y no puede iniciarse.");

        EstadoRuta = EstadoRuta.EnCurso;
    }

    public void Completar()
    {
        if (EstadoRuta is EstadoRuta.Completada or EstadoRuta.Cancelada)
            return;

        EstadoRuta = EstadoRuta.Completada;
    }

    /// <summary>Reordena paradas asignando secuencias consecutivas únicas.</summary>
    public void Reordenar(IReadOnlyDictionary<Guid, int> nuevaSecuenciaPorOrden)
    {
        if (EstadoRuta is EstadoRuta.Completada or EstadoRuta.Cancelada)
            throw new DomainException("No se puede reordenar una ruta finalizada.");

        var ids = Ordenes.Select(o => o.Id).ToHashSet();
        if (nuevaSecuenciaPorOrden.Count != ids.Count ||
            nuevaSecuenciaPorOrden.Keys.Any(id => !ids.Contains(id)))
            throw new DomainException("Debe enviarse una secuencia para cada parada de la ruta.");

        foreach (var orden in Ordenes)
        {
            if (!nuevaSecuenciaPorOrden.TryGetValue(orden.Id, out var secuencia))
                throw new DomainException($"Falta la secuencia de la parada '{orden.Id}'.");

            orden.Reordenar(secuencia);
        }

        var secuencias = Ordenes.Select(o => o.OrdenSecuencia).OrderBy(s => s).ToList();
        if (!secuencias.SequenceEqual(Enumerable.Range(1, Ordenes.Count)))
            throw new DomainException("Las secuencias de las paradas deben ser consecutivas, únicas y mayores que cero.");
    }

    public bool TodasLasOrdenesFinalizadas() =>
        Ordenes.Count > 0 && Ordenes.All(o => o.EstaFinalizada);

    public void ValidarDatos()
    {
        if (string.IsNullOrWhiteSpace(CodigoRuta))
            throw new DomainException("El código de ruta es obligatorio.");

        if (string.IsNullOrWhiteSpace(ZonaDestino))
            throw new DomainException("La zona de destino es obligatoria.");

        if (RepartidorId == Guid.Empty)
            throw new DomainException("La ruta debe tener un repartidor asignado.");

        if (VehiculoId == Guid.Empty)
            throw new DomainException("La ruta debe tener un vehículo asignado.");
    }
}
