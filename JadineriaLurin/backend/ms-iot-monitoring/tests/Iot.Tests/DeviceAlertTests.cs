using System;
using Iot.Domain.Entities;
using Iot.Domain.Enums;
using Xunit;

namespace Iot.Tests;

public class DeviceAlertTests
{
    [Fact]
    public void DeviceAlert_CanBeCreated()
    {
        var alert = DeviceAlert.Create(
            "ESP32-01",
            AlertIssueType.HARDWARE_DISCONNECTED,
            "Sin conexion",
            DateTime.UtcNow);

        Assert.False(alert.IsResolved);
        Assert.Equal("ESP32-01", alert.DeviceCode);
        Assert.Equal(AlertIssueType.HARDWARE_DISCONNECTED, alert.IssueType);
    }
}
