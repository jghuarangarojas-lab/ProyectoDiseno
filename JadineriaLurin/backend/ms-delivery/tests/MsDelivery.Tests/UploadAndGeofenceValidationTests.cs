using System.IO;
using MsDelivery.Application.Validation;
using Xunit;

namespace MsDelivery.Tests;

/// <summary>
/// Un archivo con extensión de imagen pero contenido ejecutable y un GPS
/// dentro de Lima pero lejos de la orden deben rechazarse antes de almacenarse.
/// </summary>
public sealed class UploadAndGeofenceValidationTests
{
    private static readonly PodUploadOptions Options = new();

    [Fact]
    public void ValidateImage_ExeRenombradoJpg_SeRechaza()
    {
        // MZ: cabecera de un ejecutable de Windows.
        using var contenido = new MemoryStream(new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03 });

        Assert.NotNull(PodUploadValidator.ValidateImage(contenido, Options, "foto de evidencia"));
        Assert.Null(PodUploadValidator.DetectExtension(contenido));
    }

    [Fact]
    public void ValidateImage_PngValido_SeAceptaYDetectaExtension()
    {
        byte[] png =
        [
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x0D
        ];
        using var contenido = new MemoryStream(png);

        Assert.Null(PodUploadValidator.ValidateImage(contenido, Options));
        Assert.Equal(".png", PodUploadValidator.DetectExtension(contenido));
        Assert.Equal(0, contenido.Position);
    }

    [Fact]
    public void ValidateDistrictDistance_GpsValidoPeroOtroDistrito_SeRechaza()
    {
        // (-12.046, -77.043) es Lima Centro: válido según bounding box, pero a
        // ~73 km del centro de Lurín configurado para la orden.
        var error = PodUploadValidator.ValidateDistrictDistance(
            -12.0464, -77.0428, "Lurín", Options);

        Assert.NotNull(error);
        Assert.Contains("Lurín", error);
    }

    [Fact]
    public void ValidateDistrictDistance_CoordenadaCercanaAlDistrito_SeAcepta()
    {
        var error = PodUploadValidator.ValidateDistrictDistance(
            -12.2820, -76.7920, "Lurín", Options);

        Assert.Null(error);
    }

    [Fact]
    public void DistanciaKm_CoordenadasIdenticas_Cero()
    {
        Assert.Equal(0d, PodUploadValidator.DistanciaKm(-12.28, -76.79, -12.28, -76.79), 6);
    }
}
