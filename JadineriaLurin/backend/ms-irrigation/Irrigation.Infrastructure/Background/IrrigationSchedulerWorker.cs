using Irrigation.Application.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Irrigation.Infrastructure.Background;

/// <summary>
/// Watchdog que cada segundo revisa timeouts de ACK y cierres programados.
/// </summary>
public sealed class IrrigationSchedulerWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<IrrigationSchedulerWorker> _logger;

    public IrrigationSchedulerWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<IrrigationSchedulerWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("IrrigationSchedulerWorker iniciado (intervalo {Interval})", Interval);

        // Antes del primer ciclo: cerrar preventivamente órdenes que quedaron
        // activas tras un SIGKILL/reinicio (válvula potencialmente abierta).
        try
        {
            using var startupScope = _scopeFactory.CreateScope();
            var startupControl = startupScope.ServiceProvider.GetRequiredService<IIrrigationControlService>();
            await startupControl.ReconcileOnStartupAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "No se pudo reconciliar el estado de riego al arrancar");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var controlService = scope.ServiceProvider.GetRequiredService<IIrrigationControlService>();
                await controlService.RunScheduledChecksAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Error en el ciclo del watchdog de riego");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
