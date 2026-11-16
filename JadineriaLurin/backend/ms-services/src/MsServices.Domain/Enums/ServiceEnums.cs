namespace MsServices.Domain.Enums;

/// <summary>Categorías comerciales del catálogo de servicios.</summary>
public enum CategoriaServicio
{
    Paisajismo,
    Mantenimiento,
    ControlPlagas
}

/// <summary>Etapas del ciclo de vida de un proyecto de paisajismo.</summary>
public enum EstadoProyectoEnum
{
    Solicitud,
    VisitaTecnica,
    PresupuestoEnviado,
    DisenoAprobado,
    Contratado,
    EnEjecucion,
    Finalizado,
    Cancelado
}

/// <summary>Tipos de archivo técnico entregables al cliente y al personal de campo.</summary>
public enum TipoArchivo
{
    Plano2D,
    Render3D,
    FichaTecnica
}

/// <summary>Estado de pago de una cuota del cronograma financiero.</summary>
public enum EstadoPago
{
    Pendiente,
    Pagado,
    Vencido
}

/// <summary>Estado de pago simplificado de una cita de mantenimiento.</summary>
public enum EstadoPagoCita
{
    Pendiente,
    Pagado
}

/// <summary>Servicios de mantenimiento que atiende la cuadrilla de jardineros.</summary>
public enum TipoServicioMantenimiento
{
    Poda,
    Fertilizacion,
    Deshierbe,
    InspeccionTecnica
}

/// <summary>Estado operativo de una cita de mantenimiento.</summary>
public enum EstadoCita
{
    Programada,
    EnProceso,
    Completada,
    Cancelada
}
