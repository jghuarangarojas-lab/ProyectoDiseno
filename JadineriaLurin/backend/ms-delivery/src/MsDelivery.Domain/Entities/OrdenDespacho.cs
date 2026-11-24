using MsDelivery.Domain.Enums;
using MsDelivery.Domain.Exceptions;

namespace MsDelivery.Domain.Entities;

/// <summary>Orden de última milla, pendiente de consolidación o asignada a una ruta.</summary>
public class OrdenDespacho
{
    public Guid Id { get; set; }
    public Guid? RutaDespachoId { get; set; }
    public RutaDespacho? RutaDespacho { get; set; }
    public Guid VentaId { get; set; }
    public Guid? ProyectoId { get; set; }
    public string ClienteNombre { get; set; } = null!;
    public string ClienteTelefono { get; set; } = null!;
    public string DireccionEntrega { get; set; } = null!;
    public string Distrito { get; set; } = null!;
    public string? ReferenciaUbicacion { get; set; }
    public string? NotasEspeciales { get; set; }
    public decimal PesoKg { get; set; }
    public decimal VolumenM3 { get; set; }
    public int OrdenSecuencia { get; set; }
    public EstadoOrdenDespacho Estado { get; set; } = EstadoOrdenDespacho.PendienteConsolidacion;
    public string? MotivoFallo { get; set; }
    public string? FotoIncidenciaUrl { get; set; }
    public PruebaEntrega? PruebaEntrega { get; set; }

    public void AsignarARuta(Guid rutaDespachoId, int ordenSecuencia)
    {
        if (Estado != EstadoOrdenDespacho.PendienteConsolidacion)
            throw new EstadoOrdenInvalidoException(Estado, EstadoOrdenDespacho.PendienteConsolidacion);

        if (ordenSecuencia <= 0)
            throw new DomainException("La secuencia de la parada debe ser mayor que cero.");

        RutaDespachoId = rutaDespachoId;
        OrdenSecuencia = ordenSecuencia;
        Estado = EstadoOrdenDespacho.Programado;
        MotivoFallo = null;
    }

    public void Reordenar(int nuevoOrdenSecuencia)
    {
        if (nuevoOrdenSecuencia <= 0)
            throw new DomainException("La nueva secuencia de la parada debe ser mayor que cero.");

        OrdenSecuencia = nuevoOrdenSecuencia;
    }

    public void IniciarTransito()
    {
        if (Estado != EstadoOrdenDespacho.Programado)
            throw new EstadoOrdenInvalidoException(Estado, EstadoOrdenDespacho.Programado);

        Estado = EstadoOrdenDespacho.EnTransito;
    }

    /// <summary>
    /// Invariante POD: solo se permite Entregado cuando la prueba contiene
    /// firma Base64, foto de evidencia y coordenadas GPS válidas.
    /// </summary>
    public void RegistrarEntrega(PruebaEntrega prueba)
    {
        ArgumentNullException.ThrowIfNull(prueba);

        if (Estado != EstadoOrdenDespacho.EnTransito && Estado != EstadoOrdenDespacho.Programado)
            throw new EstadoOrdenInvalidoException(Estado, EstadoOrdenDespacho.EnTransito);

        if (prueba.OrdenDespachoId != Id)
            throw new DomainException("La prueba de entrega no corresponde a esta orden.");

        prueba.ValidarIntegridad();

        PruebaEntrega = prueba;
        Estado = EstadoOrdenDespacho.Entregado;
        MotivoFallo = null;
    }

    public void MarcarFallido(string motivoFallo)
    {
        if (string.IsNullOrWhiteSpace(motivoFallo))
            throw new DomainException("El motivo de la incidencia es obligatorio.");

        if (Estado is EstadoOrdenDespacho.Entregado or EstadoOrdenDespacho.PendienteConsolidacion)
            throw new EstadoOrdenInvalidoException(Estado, EstadoOrdenDespacho.EnTransito);

        Estado = EstadoOrdenDespacho.Fallido;
        MotivoFallo = motivoFallo.Trim();
    }

    public void DevolverAPendienteConsolidacion()
    {
        Estado = EstadoOrdenDespacho.PendienteConsolidacion;
        RutaDespachoId = null;
        OrdenSecuencia = 0;
        MotivoFallo = null;
    }

    public bool EstaFinalizada => Estado is EstadoOrdenDespacho.Entregado or EstadoOrdenDespacho.Fallido;

    public void ValidarDatos()
    {
        if (VentaId == Guid.Empty)
            throw new DomainException("La orden debe indicar la venta de origen (VentaId).");

        if (string.IsNullOrWhiteSpace(ClienteNombre))
            throw new DomainException("El nombre del cliente es obligatorio.");

        if (string.IsNullOrWhiteSpace(ClienteTelefono))
            throw new DomainException("El teléfono del cliente es obligatorio.");

        if (string.IsNullOrWhiteSpace(DireccionEntrega))
            throw new DomainException("La dirección de entrega es obligatoria.");

        if (string.IsNullOrWhiteSpace(Distrito))
            throw new DomainException("El distrito de entrega es obligatorio.");

        if (PesoKg < 0 || VolumenM3 < 0)
            throw new DomainException("El peso y el volumen no pueden ser negativos.");
    }
}
