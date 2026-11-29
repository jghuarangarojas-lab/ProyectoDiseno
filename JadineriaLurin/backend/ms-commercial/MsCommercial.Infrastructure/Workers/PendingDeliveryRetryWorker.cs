using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MsCommercial.Application.Interfaces;

namespace MsCommercial.Infrastructure.Workers;

/// <summary>
/// Reintenta cada 30 s las entregas pendientes registradas en el outbox JSON.
/// El reintento pasa por <see cref="ISaleService"/>, que usa <c>IDeliveryClient</c>:
/// ese cliente está construido con el <c>IHttpClientFactory</c> ya registrado en
/// la aplicación, por lo que no se crea un HttpClient nuevo ni se cambia DI de Program.
/// El backoff acotado se calcula en SaleService (30 s, 1, 2, 4, 8 min, máx. 5 min).
/// </summary>
public sealed class PendingDeliveryRetryWorker : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PendingDeliveryRetryWorker> _logger;

    public PendingDeliveryRetryWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<PendingDeliveryRetryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalo);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var servicio = scope.ServiceProvider.GetRequiredService<ISaleService>();

                var pendientes = await servicio.GetPendingDeliveriesAsync(stoppingToken);
                var ahora = DateTime.UtcNow;

                foreach (var pendiente in pendientes.Where(p => p.NextAttemptAtUtc <= ahora))
                {
                    try
                    {
                        await servicio.RetryPendingDeliveryAsync(pendiente.VentaId, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex,
                            "El worker no pudo reintentar la entrega de la venta {VentaId}.",
                            pendiente.VentaId);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fallo en el ciclo de reintento de entregas pendientes.");
            }
        }
    }
}
