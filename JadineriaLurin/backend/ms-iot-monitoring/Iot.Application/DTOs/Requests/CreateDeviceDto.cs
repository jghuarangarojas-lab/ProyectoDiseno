using System.ComponentModel.DataAnnotations;
using Iot.Domain.Entities;

namespace Iot.Application.DTOs.Requests;

/// <summary>
/// Contrato de alta compatible con el cliente anterior (DeviceCode /
/// CurrentSectorArea) y con el formulario actual de vinculación ESP32
/// (CodigoNodo / CodigoSector). Basta con enviar uno de cada par: el
/// controlador resuelve el alias antes de crear el dispositivo.
/// </summary>
public sealed record CreateDeviceDto : IValidatableObject
{
    [StringLength(IotDevice.MaxDeviceCodeLength, ErrorMessage = "DeviceCode no puede superar los 64 caracteres.")]
    public string DeviceCode { get; init; } = string.Empty;

    [Required(ErrorMessage = "MacAddress es obligatoria.")]
    [RegularExpression("^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$", ErrorMessage = "MacAddress debe tener el formato XX:XX:XX:XX:XX:XX.")]
    public string MacAddress { get; init; } = string.Empty;

    [StringLength(IotDevice.MaxSectorAreaLength, ErrorMessage = "CurrentSectorArea no puede superar los 32 caracteres.")]
    public string CurrentSectorArea { get; init; } = string.Empty;

    [StringLength(64, ErrorMessage = "CodigoNodo no puede superar los 64 caracteres.")]
    public string CodigoNodo { get; init; } = string.Empty;

    public Guid SectorId { get; init; }

    [StringLength(32, ErrorMessage = "CodigoSector no puede superar los 32 caracteres.")]
    public string CodigoSector { get; init; } = string.Empty;

    public string IpLocal { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(DeviceCode) && string.IsNullOrWhiteSpace(CodigoNodo))
        {
            yield return new ValidationResult(
                "Indica DeviceCode o CodigoNodo.",
                new[] { nameof(DeviceCode), nameof(CodigoNodo) });
        }

        if (string.IsNullOrWhiteSpace(CurrentSectorArea) && string.IsNullOrWhiteSpace(CodigoSector))
        {
            yield return new ValidationResult(
                "Indica CurrentSectorArea o CodigoSector.",
                new[] { nameof(CurrentSectorArea), nameof(CodigoSector) });
        }
    }
}
