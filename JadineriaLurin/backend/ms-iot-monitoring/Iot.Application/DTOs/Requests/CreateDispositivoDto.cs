using System.ComponentModel.DataAnnotations;

namespace Iot.Application.DTOs.Requests;

/// <summary>Contrato de vinculación de un ESP32 a un sector del vivero.</summary>
public sealed record CreateDispositivoDto
{
    [Required(ErrorMessage = "MacAddress es obligatoria.")]
    [RegularExpression("^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$", ErrorMessage = "MacAddress debe tener el formato XX:XX:XX:XX:XX:XX.")]
    public string MacAddress { get; init; } = string.Empty;

    [Required(ErrorMessage = "CodigoNodo es obligatorio.")]
    [StringLength(64, MinimumLength = 1)]
    public string CodigoNodo { get; init; } = string.Empty;

    public Guid SectorId { get; init; }

    [Required(ErrorMessage = "CodigoSector es obligatorio.")]
    [StringLength(32, MinimumLength = 1)]
    public string CodigoSector { get; init; } = string.Empty;

    public string IpLocal { get; init; } = string.Empty;
}
