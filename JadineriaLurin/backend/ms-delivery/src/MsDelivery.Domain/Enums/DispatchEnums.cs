namespace MsDelivery.Domain.Enums;

/// <summary>Estados operativos de un vehículo de reparto.</summary>
public enum EstadoVehiculo
{
    Disponible = 0,
    EnRuta = 1,
    Mantenimiento = 2
}

/// <summary>Estados del ciclo de vida de una ruta de despacho.</summary>
public enum EstadoRuta
{
    Planificada = 0,
    EnCurso = 1,
    Completada = 2,
    Cancelada = 3
}

/// <summary>Estados de una orden dentro del proceso de última milla.</summary>
public enum EstadoOrdenDespacho
{
    PendienteConsolidacion = 0,
    Programado = 1,
    EnTransito = 2,
    Entregado = 3,
    Fallido = 4
}

public static class EstadoVehiculoExtensions
{
    public static string ToCode(this EstadoVehiculo estado) => estado switch
    {
        EstadoVehiculo.Disponible => "DISPONIBLE",
        EstadoVehiculo.EnRuta => "EN_RUTA",
        EstadoVehiculo.Mantenimiento => "MANTENIMIENTO",
        _ => throw new ArgumentOutOfRangeException(nameof(estado), estado, null)
    };

    public static EstadoVehiculo FromCode(string code) => Normalize(code) switch
    {
        "DISPONIBLE" => EstadoVehiculo.Disponible,
        "ENRUTA" => EstadoVehiculo.EnRuta,
        "MANTENIMIENTO" => EstadoVehiculo.Mantenimiento,
        _ => throw new ArgumentException(
            $"Estado de vehículo inválido: '{code}'. Valores permitidos: DISPONIBLE, EN_RUTA, MANTENIMIENTO.")
    };

    private static string Normalize(string value) =>
        (value ?? string.Empty).Trim().ToUpperInvariant().Replace("_", string.Empty).Replace(" ", string.Empty);
}

public static class EstadoRutaExtensions
{
    public static string ToCode(this EstadoRuta estado) => estado switch
    {
        EstadoRuta.Planificada => "PLANIFICADA",
        EstadoRuta.EnCurso => "EN_CURSO",
        EstadoRuta.Completada => "COMPLETADA",
        EstadoRuta.Cancelada => "CANCELADA",
        _ => throw new ArgumentOutOfRangeException(nameof(estado), estado, null)
    };

    public static EstadoRuta FromCode(string code) => Normalize(code) switch
    {
        "PLANIFICADA" => EstadoRuta.Planificada,
        "ENCURSO" => EstadoRuta.EnCurso,
        "COMPLETADA" => EstadoRuta.Completada,
        "CANCELADA" => EstadoRuta.Cancelada,
        _ => throw new ArgumentException(
            $"Estado de ruta inválido: '{code}'. Valores permitidos: PLANIFICADA, EN_CURSO, COMPLETADA, CANCELADA.")
    };

    private static string Normalize(string value) =>
        (value ?? string.Empty).Trim().ToUpperInvariant().Replace("_", string.Empty).Replace(" ", string.Empty);
}

public static class EstadoOrdenDespachoExtensions
{
    public static string ToCode(this EstadoOrdenDespacho estado) => estado switch
    {
        EstadoOrdenDespacho.PendienteConsolidacion => "PENDIENTE_CONSOLIDACION",
        EstadoOrdenDespacho.Programado => "PROGRAMADO",
        EstadoOrdenDespacho.EnTransito => "EN_TRANSITO",
        EstadoOrdenDespacho.Entregado => "ENTREGADO",
        EstadoOrdenDespacho.Fallido => "FALLIDO",
        _ => throw new ArgumentOutOfRangeException(nameof(estado), estado, null)
    };

    public static EstadoOrdenDespacho FromCode(string code) => Normalize(code) switch
    {
        "PENDIENTECONSOLIDACION" => EstadoOrdenDespacho.PendienteConsolidacion,
        "PROGRAMADO" => EstadoOrdenDespacho.Programado,
        "ENTRANSITO" => EstadoOrdenDespacho.EnTransito,
        "ENTREGADO" => EstadoOrdenDespacho.Entregado,
        "FALLIDO" => EstadoOrdenDespacho.Fallido,
        _ => throw new ArgumentException(
            $"Estado de orden inválido: '{code}'. Valores permitidos: PENDIENTE_CONSOLIDACION, PROGRAMADO, EN_TRANSITO, ENTREGADO, FALLIDO.")
    };

    private static string Normalize(string value) =>
        (value ?? string.Empty).Trim().ToUpperInvariant().Replace("_", string.Empty).Replace(" ", string.Empty);
}
