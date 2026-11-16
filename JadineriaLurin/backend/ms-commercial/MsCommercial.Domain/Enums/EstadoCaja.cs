namespace MsCommercial.Domain.Enums;

public enum EstadoCaja
{
    Abierta = 1,
    Cerrada = 2
}

public static class EstadoCajaExtensions
{
    public static string ToCode(this EstadoCaja estado) => estado switch
    {
        EstadoCaja.Abierta => "ABIERTA",
        EstadoCaja.Cerrada => "CERRADA",
        _ => throw new ArgumentOutOfRangeException(nameof(estado), estado, null)
    };
}
