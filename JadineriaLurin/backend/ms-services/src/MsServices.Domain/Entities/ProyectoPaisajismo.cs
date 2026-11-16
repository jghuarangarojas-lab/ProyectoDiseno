using MsServices.Domain.Enums;
using MsServices.Domain.Exceptions;

namespace MsServices.Domain.Entities;

/// <summary>
/// Agregado raíz que representa un proyecto de paisajismo desde la solicitud
/// inicial hasta la ejecución y cierre de la obra.
/// </summary>
public class ProyectoPaisajismo
{
    private static readonly Dictionary<EstadoProyectoEnum, EstadoProyectoEnum[]> TransicionesPermitidas = new()
    {
        [EstadoProyectoEnum.Solicitud] = new[] { EstadoProyectoEnum.VisitaTecnica, EstadoProyectoEnum.Cancelado },
        [EstadoProyectoEnum.VisitaTecnica] = new[] { EstadoProyectoEnum.PresupuestoEnviado, EstadoProyectoEnum.Cancelado },
        [EstadoProyectoEnum.PresupuestoEnviado] = new[] { EstadoProyectoEnum.DisenoAprobado, EstadoProyectoEnum.Cancelado },
        [EstadoProyectoEnum.DisenoAprobado] = new[] { EstadoProyectoEnum.Contratado, EstadoProyectoEnum.Cancelado },
        [EstadoProyectoEnum.Contratado] = new[] { EstadoProyectoEnum.EnEjecucion, EstadoProyectoEnum.Cancelado },
        [EstadoProyectoEnum.EnEjecucion] = new[] { EstadoProyectoEnum.Finalizado, EstadoProyectoEnum.Cancelado },
        [EstadoProyectoEnum.Finalizado] = Array.Empty<EstadoProyectoEnum>(),
        [EstadoProyectoEnum.Cancelado] = Array.Empty<EstadoProyectoEnum>()
    };

    public Guid Id { get; private set; }
    public string CodigoProyecto { get; private set; } = null!;
    public Guid ClienteId { get; private set; }
    public Guid ServicioCatalogoId { get; private set; }
    public string NombreProyecto { get; private set; } = null!;
    public string DescripcionRequerimiento { get; private set; } = null!;
    public string DireccionObra { get; private set; } = null!;
    public decimal PresupuestoTotal { get; private set; }
    public EstadoProyectoEnum Estado { get; private set; }
    public DateTime FechaCreacion { get; private set; }
    public string? DescripcionTecnica { get; private set; }
    public string? ComentariosCliente { get; private set; }
    public DateTime FechaActualizacion { get; private set; }

    public ServicioCatalogo? ServicioCatalogo { get; private set; }
    public List<ArchivoTecnico> ArchivosTecnicos { get; private set; } = new();
    public List<CuotaPago> Cuotas { get; private set; } = new();
    public Contrato? Contrato { get; private set; }

    private ProyectoPaisajismo()
    {
    }

    public static ProyectoPaisajismo Crear(
        Guid clienteId,
        Guid servicioCatalogoId,
        string nombreProyecto,
        string descripcionRequerimiento,
        string direccionObra,
        DateTime fechaCreacion)
    {
        if (clienteId == Guid.Empty)
            throw new DomainException("El cliente es obligatorio.");

        if (servicioCatalogoId == Guid.Empty)
            throw new DomainException("El servicio del catálogo es obligatorio.");

        if (string.IsNullOrWhiteSpace(nombreProyecto))
            throw new DomainException("El nombre del proyecto es obligatorio.");

        if (string.IsNullOrWhiteSpace(descripcionRequerimiento))
            throw new DomainException("La descripción del requerimiento es obligatoria.");

        if (string.IsNullOrWhiteSpace(direccionObra))
            throw new DomainException("La dirección de la obra es obligatoria.");

        return new ProyectoPaisajismo
        {
            Id = Guid.NewGuid(),
            CodigoProyecto = GenerarCodigo(fechaCreacion),
            ClienteId = clienteId,
            ServicioCatalogoId = servicioCatalogoId,
            NombreProyecto = nombreProyecto.Trim(),
            DescripcionRequerimiento = descripcionRequerimiento.Trim(),
            DireccionObra = direccionObra.Trim(),
            PresupuestoTotal = 0m,
            Estado = EstadoProyectoEnum.Solicitud,
            FechaCreacion = fechaCreacion,
            FechaActualizacion = fechaCreacion
        };
    }

    /// <summary>
    /// Registra el resultado de la visita técnica y el presupuesto acordado.
    /// Si <paramref name="avanzarEstado"/> vale "PresupuestoEnviado", el proyecto avanza.
    /// </summary>
    public void RegistrarPropuesta(
        decimal presupuestoTotal,
        string descripcionTecnica,
        string? avanzarEstado,
        DateTime fechaActualizacion)
    {
        if (Estado is EstadoProyectoEnum.Contratado or EstadoProyectoEnum.EnEjecucion
            or EstadoProyectoEnum.Finalizado or EstadoProyectoEnum.Cancelado)
            throw new DomainException($"No se puede modificar la propuesta de un proyecto en estado {Estado}.");

        if (presupuestoTotal <= 0)
            throw new DomainException("El presupuesto total debe ser mayor a cero.");

        if (string.IsNullOrWhiteSpace(descripcionTecnica))
            throw new DomainException("La descripción técnica de la propuesta es obligatoria.");

        PresupuestoTotal = decimal.Round(presupuestoTotal, 2, MidpointRounding.AwayFromZero);
        DescripcionTecnica = descripcionTecnica.Trim();

        if (Estado == EstadoProyectoEnum.Solicitud)
            Estado = EstadoProyectoEnum.VisitaTecnica;

        if (!string.IsNullOrWhiteSpace(avanzarEstado))
        {
            if (!Enum.TryParse<EstadoProyectoEnum>(avanzarEstado.Trim(), ignoreCase: true, out var destino)
                || destino != EstadoProyectoEnum.PresupuestoEnviado)
            {
                throw new DomainException(
                    "El único avance permitido al registrar una propuesta es 'PresupuestoEnviado'.");
            }

            CambiarEstado(destino, fechaActualizacion);
        }

        FechaActualizacion = fechaActualizacion;
    }

    /// <summary>El cliente aprueba el diseño y el presupuesto presentado.</summary>
    public void AprobarDiseno(string? comentariosCliente, DateTime fechaActualizacion)
    {
        if (PresupuestoTotal <= 0)
            throw new DomainException("No se puede aprobar el diseño sin un presupuesto total mayor a cero.");

        if (Estado != EstadoProyectoEnum.PresupuestoEnviado)
            throw new DomainException(
                $"Solo se puede aprobar el diseño cuando el proyecto está en PresupuestoEnviado. Estado actual: {Estado}.");

        Estado = EstadoProyectoEnum.DisenoAprobado;
        ComentariosCliente = string.IsNullOrWhiteSpace(comentariosCliente)
            ? null
            : comentariosCliente.Trim();
        FechaActualizacion = fechaActualizacion;
    }

    /// <summary>Valida la regla de negocio: no se firma contrato sin diseño aprobado.</summary>
    public void AsegurarFirmaPermitida()
    {
        if (Estado != EstadoProyectoEnum.DisenoAprobado)
            throw new DomainException(
                $"No se puede firmar el contrato si el proyecto no está en Diseño Aprobado. Estado actual: {Estado}.");

        if (PresupuestoTotal <= 0)
            throw new DomainException("No se puede firmar el contrato sin presupuesto total definido.");

        if (Cuotas.Count == 0)
            throw new DomainException("No se puede firmar el contrato sin un cronograma de cuotas.");

        var totalCuotas = decimal.Round(Cuotas.Sum(c => c.Monto), 2, MidpointRounding.AwayFromZero);
        if (totalCuotas != decimal.Round(PresupuestoTotal, 2, MidpointRounding.AwayFromZero))
            throw new DomainException(
                $"La suma de las cuotas (S/ {totalCuotas:N2}) debe ser igual al presupuesto total (S/ {PresupuestoTotal:N2}).");
    }

    public void MarcarContratado(DateTime fechaActualizacion)
    {
        AsegurarFirmaPermitida();
        Estado = EstadoProyectoEnum.Contratado;
        FechaActualizacion = fechaActualizacion;
    }

    /// <summary>
    /// Reemplaza el cronograma de cuotas personalizadas y valida que la suma
    /// coincida exactamente con el presupuesto total del proyecto.
    /// </summary>
    public void EstablecerCuotas(IEnumerable<CuotaPago> cuotas, DateTime fechaActualizacion)
    {
        var lista = cuotas.ToList();

        if (lista.Count == 0)
            throw new DomainException("Debe registrar al menos una cuota personalizada.");

        if (PresupuestoTotal <= 0)
            throw new DomainException(
                "El proyecto aún no tiene presupuesto total. Registre la propuesta antes de definir las cuotas.");

        if (lista.Select(c => c.NumeroCuota).Distinct().Count() != lista.Count)
            throw new DomainException("Los números de cuota no pueden repetirse.");

        var total = decimal.Round(lista.Sum(c => c.Monto), 2, MidpointRounding.AwayFromZero);
        var presupuesto = decimal.Round(PresupuestoTotal, 2, MidpointRounding.AwayFromZero);

        if (total != presupuesto)
            throw new DomainException(
                $"La suma de las cuotas (S/ {total:N2}) debe ser exactamente igual al presupuesto total (S/ {presupuesto:N2}). " +
                $"Diferencia: S/ {Math.Abs(presupuesto - total):N2}.");

        Cuotas.Clear();
        Cuotas.AddRange(lista.OrderBy(c => c.NumeroCuota));
        FechaActualizacion = fechaActualizacion;
    }

    public void AgregarArchivo(ArchivoTecnico archivo, DateTime fechaActualizacion)
    {
        if (archivo.ProyectoId != Id)
            throw new DomainException("El archivo técnico no corresponde a este proyecto.");

        ArchivosTecnicos.Add(archivo);
        FechaActualizacion = fechaActualizacion;
    }

    public void AsignarContrato(Contrato contrato, DateTime fechaActualizacion)
    {
        if (contrato.ProyectoId != Id)
            throw new DomainException("El contrato no corresponde a este proyecto.");

        Contrato = contrato;
        FechaActualizacion = fechaActualizacion;
    }

    public void CambiarEstado(EstadoProyectoEnum destino, DateTime fechaActualizacion)
    {
        if (destino == Estado)
            throw new DomainException($"El proyecto ya se encuentra en estado {Estado}.");

        var permitidos = TransicionesPermitidas[Estado];
        if (!permitidos.Contains(destino))
            throw new DomainException(
                $"No se puede cambiar el proyecto de {Estado} a {destino}. " +
                $"Transiciones permitidas: {(permitidos.Length == 0 ? "ninguna (estado final)" : string.Join(", ", permitidos))}.");

        Estado = destino;
        FechaActualizacion = fechaActualizacion;
    }

    private static string GenerarCodigo(DateTime fecha) =>
        $"PRY-{fecha:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
}
