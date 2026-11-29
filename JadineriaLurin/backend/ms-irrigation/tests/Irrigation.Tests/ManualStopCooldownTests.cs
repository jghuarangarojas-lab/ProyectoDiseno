using System;
using Irrigation.Domain.Entities;
using Xunit;

namespace Irrigation.Tests;

/// <summary>
/// Verifica la gracia de 5 minutos tras una detención manual. La regla de 3
/// lecturas no debe volver a abrir la válvula durante ese periodo.
/// </summary>
public class ManualStopCooldownTests
{
    private static readonly DateTime T0 = new(2026, 11, 29, 6, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Gracia = TimeSpan.FromMinutes(5);

    [Fact]
    public void SectorSinDetencionManual_NoTieneGracia()
    {
        var sector = SectorRiego.Create("SEC-01", "Vivero", 300);

        Assert.False(sector.EstaEnGraciaDetencionManual(T0, Gracia));
        Assert.Equal(0, sector.SegundosRestantesGraciaDetencionManual(T0, Gracia));
    }

    [Fact]
    public void TrasDetencionManual_GraciaDuraCincoMinutos()
    {
        var sector = SectorRiego.Create("SEC-01", "Vivero", 300);
        sector.RegistrarDetencionManual(T0);

        Assert.True(sector.EstaEnGraciaDetencionManual(T0.AddSeconds(1), Gracia));
        Assert.Equal(299, sector.SegundosRestantesGraciaDetencionManual(T0.AddSeconds(1), Gracia));

        Assert.True(sector.EstaEnGraciaDetencionManual(T0.AddMinutes(4).AddSeconds(59), Gracia));
        Assert.Equal(1, sector.SegundosRestantesGraciaDetencionManual(T0.AddMinutes(4).AddSeconds(59), Gracia));

        Assert.False(sector.EstaEnGraciaDetencionManual(T0.AddMinutes(5), Gracia));
        Assert.Equal(0, sector.SegundosRestantesGraciaDetencionManual(T0.AddMinutes(5), Gracia));
    }

    [Fact]
    public void NuevaDetencionManual_ReiniciaLaGracia()
    {
        var sector = SectorRiego.Create("SEC-01", "Vivero", 300);
        sector.RegistrarDetencionManual(T0);

        Assert.False(sector.EstaEnGraciaDetencionManual(T0.AddMinutes(5), Gracia));

        sector.RegistrarDetencionManual(T0.AddMinutes(5));

        Assert.True(sector.EstaEnGraciaDetencionManual(T0.AddMinutes(5).AddSeconds(1), Gracia));
        Assert.Equal(299, sector.SegundosRestantesGraciaDetencionManual(T0.AddMinutes(5).AddSeconds(1), Gracia));
    }
}
