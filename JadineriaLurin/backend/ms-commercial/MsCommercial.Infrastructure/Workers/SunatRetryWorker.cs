using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MsCommercial.Application.Interfaces;

namespace MsCommercial.Infrastructure.Workers;

/// <summary>
/// Reenvía comprobantes en contingencia y regenera los PDF no almacenados tras
/// una aceptación de SUNAT. El backoff (1/5/15/30/60 min) y el reclamo con
/// FOR UPDATE SKIP LOCKED viven en el dominio y en el repositorio, respectivamente.
/// </summary>
public sealed class SunatRetryWorker : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SunatRetryWorker> _logger;

    public SunatRetryWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<SunatRetryWorker> logger)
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
                var facturas = scope.ServiceProvider.GetRequiredService<IInvoiceService>();

                var reenviados = await facturas.RetryPendingSunatAsync(stoppingToken);
                var pdfs = await facturas.RetryPendingPdfAsync(stoppingToken);

                if (reenviados > 0 || pdfs > 0)
                {
                    _logger.LogInformation(
                        "Worker SUNAT: {Reenviados} comprobantes reenviados, {Pdfs} PDF regenerados.",
                        reenviados, pdfs);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fallo en el ciclo de reintento SUNAT/PDF.");
            }
        }
    }
}
