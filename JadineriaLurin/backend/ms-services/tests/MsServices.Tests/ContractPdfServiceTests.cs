using Microsoft.Extensions.Options;
using MsServices.Domain.Entities;
using MsServices.Domain.Enums;
using MsServices.Infrastructure.Pdf;
using Xunit;

namespace MsServices.Tests;

public class ContractPdfServiceTests
{
    private static ContractPdfService CreateService() =>
        new(Options.Create(new ContractPdfOptions()));

    private static ProyectoPaisajismo CreateSampleProject()
    {
        var proyecto = ProyectoPaisajismo.Crear(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Diseño de jardín frontal",
            "Jardín con riego tecnificado",
            "Mz. C Lote 12, Lurín",
            DateTime.UtcNow);

        proyecto.RegistrarPropuesta(
            3000m, "Especies nativas y riego por goteo.",
            nameof(EstadoProyectoEnum.PresupuestoEnviado), DateTime.UtcNow);
        proyecto.AprobarDiseno(null, DateTime.UtcNow);
        proyecto.EstablecerCuotas(new[]
        {
            CuotaPago.Crear(proyecto.Id, 1, "Inicial", 1000m, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))),
            CuotaPago.Crear(proyecto.Id, 2, "Segunda", 1000m, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60))),
            CuotaPago.Crear(proyecto.Id, 3, "Final", 1000m, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(90)))
        }, DateTime.UtcNow);

        return proyecto;
    }

    private static byte[] CreateTinyPng() => Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public async Task GenerateAsync_GeneraUnPdfValidoConLaFirma()
    {
        var proyecto = CreateSampleProject();

        var pdf = await CreateService().GenerateAsync(
            proyecto, CreateTinyPng(), "cliente@correo.com");

        Assert.True(pdf.Length > 1000, $"PDF demasiado pequeño: {pdf.Length} bytes");
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }
}
