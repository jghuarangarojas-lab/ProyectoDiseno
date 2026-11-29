using System;
using Iot.Domain.Entities;
using Iot.Domain.Exceptions;
using Xunit;

namespace Iot.Tests;

public class TelemetryValidationTests
{
    [Theory]
    [InlineData(double.NaN, 22d, 55d)]
    [InlineData(42d, double.PositiveInfinity, 55d)]
    [InlineData(42d, 22d, double.NegativeInfinity)]
    [InlineData(TelemetryRecord.InvalidSensorReading, 22d, 55d)]
    [InlineData(42d, TelemetryRecord.InvalidSensorReading, 55d)]
    [InlineData(42d, 22d, TelemetryRecord.InvalidSensorReading)]
    [InlineData(-1d, 22d, 55d)]
    [InlineData(101d, 22d, 55d)]
    public void EsValida_RechazaLecturasCorruptas(double suelo, double aire, double humedadAire)
    {
        Assert.False(TelemetryRecord.EsValida(suelo, aire, humedadAire));
    }

    [Theory]
    [InlineData(0d, -10d, 0d)]
    [InlineData(100d, 65d, 100d)]
    [InlineData(42d, 22d, 55d)]
    public void EsValida_AceptaRangosFisicos(double suelo, double aire, double humedadAire)
    {
        Assert.True(TelemetryRecord.EsValida(suelo, aire, humedadAire));
    }

    [Fact]
    public void CreateForSector_ConNaN_LanzaIotDomainException()
    {
        Assert.Throws<IotDomainException>(() =>
            TelemetryRecord.CreateForSector("DEV-1", Guid.NewGuid(), Guid.NewGuid(),
                double.NaN, 22d, 55d, 80, 3.9d, DateTime.UtcNow));
    }

    [Fact]
    public void CreateForSector_ConCentinela_LanzaIotDomainException()
    {
        Assert.Throws<IotDomainException>(() =>
            TelemetryRecord.CreateForSector("DEV-1", Guid.NewGuid(), Guid.NewGuid(),
                TelemetryRecord.InvalidSensorReading, 22d, 55d, 80, 3.9d, DateTime.UtcNow));
    }
}
