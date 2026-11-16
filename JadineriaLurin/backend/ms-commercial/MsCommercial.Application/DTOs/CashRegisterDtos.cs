using System.ComponentModel.DataAnnotations;

namespace MsCommercial.Application.DTOs;

public sealed class OpenCashRegisterDto
{
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal MontoInicial { get; set; }
}

public sealed class CloseCashRegisterDto
{
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal MontoFinalReal { get; set; }
}

public sealed record CajaTurnoDto(
    Guid Id,
    Guid CajeroId,
    DateTime FechaApertura,
    DateTime? FechaCierre,
    decimal MontoInicial,
    decimal TotalVentasEfectivo,
    decimal TotalVentasDigital,
    decimal TotalVentas,
    decimal MontoEsperadoEfectivo,
    decimal? MontoFinalReal,
    decimal? Diferencia,
    string Estado);
