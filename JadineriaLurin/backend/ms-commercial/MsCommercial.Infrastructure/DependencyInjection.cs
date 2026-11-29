using LurinSmart.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Common;
using MsCommercial.Application.Interfaces.Repositories;
using MsCommercial.Infrastructure.Clients;
using MsCommercial.Infrastructure.Documents;
using MsCommercial.Infrastructure.Persistence;
using MsCommercial.Infrastructure.Persistence.Repositories;
using MsCommercial.Infrastructure.Pricing;
using MsCommercial.Infrastructure.Security;
using MsCommercial.Infrastructure.Storage;
using MsCommercial.Infrastructure.Sunat;
using MsCommercial.Infrastructure.Workers;

namespace MsCommercial.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CommercialPricingOptions>(
            configuration.GetSection(CommercialPricingOptions.SectionName));
        services.Configure<CommercialIssuerOptions>(
            configuration.GetSection(CommercialIssuerOptions.SectionName));
        services.Configure<SunatOptions>(
            configuration.GetSection(SunatOptions.SectionName));
        services.Configure<LocalReceiptStorageOptions>(
            configuration.GetSection(LocalReceiptStorageOptions.SectionName));

        services.AddDatabaseFailover(configuration);

        services.AddDbContext<CommercialDbContext>((provider, options) =>
            options
                .UseNpgsql(
                    provider.GetRequiredService<DatabaseFailoverState>().ActiveConnection,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "commercial"))
                .UseSnakeCaseNamingConvention());

        // Proveedor de policies pos.read/pos.write sin tocar Program.cs.
        services.AddSingleton<IAuthorizationPolicyProvider, CommercialAuthorizationPolicyProvider>();

        services.AddScoped<ICajaTurnoRepository, CajaTurnoRepository>();
        services.AddScoped<IVentaRepository, VentaRepository>();
        services.AddScoped<IComprobanteRepository, ComprobanteRepository>();
        services.AddScoped<ISaleTransactionFactory, EfSaleTransactionFactory>();

        services.AddSingleton<IUblDocumentGenerator, UblDocumentGenerator>();
        services.AddSingleton<IReceiptPdfGenerator, QuestPdfReceiptGenerator>();
        services.AddSingleton<IReceiptStorage, LocalReceiptStorage>();
        // El recibo vive en PostgreSQL para que todas las réplicas vean la misma
        // clave de idempotencia (UNIQUE) y se escriba dentro de la transacción.
        services.AddScoped<IPendingDeliveryOutbox, PostgresPendingDeliveryOutbox>();
        services.AddSingleton<IQrCodeGenerator, QrCodeGenerator>();
        services.AddSingleton<IProductPriceProvider, ConfiguredProductPriceProvider>();

        // Con OSE configurado se usa el envío HTTP real; sin él se mantiene el
        // mock local para desarrollo/pruebas (Sunat:ForceContingency aplica a ambos).
        if (!string.IsNullOrWhiteSpace(configuration["Sunat:OseEndpoint"]))
        {
            services.AddHttpClient(SunatBillingService.HttpClientName, client =>
            {
                client.BaseAddress = BuildBaseAddress(
                    configuration["Sunat:OseEndpoint"],
                    "http://localhost/");
                var segundos = configuration.GetValue<int?>("Sunat:TimeoutSeconds") ?? 4;
                client.Timeout = TimeSpan.FromSeconds(Math.Clamp(segundos, 1, 120));
            });
            services.AddSingleton<ISunatBillingService, SunatBillingService>();
        }
        else
        {
            services.AddSingleton<ISunatBillingService, MockSunatBillingService>();
        }

        // Los endpoints internos de ms-inventory y ms-delivery exigen permisos;
        // el token compartido los autentica como servicio sin usuario en sesión.
        var serviceToken = configuration["PlatformSecurity:ServiceToken"];
        if (string.IsNullOrWhiteSpace(serviceToken))
            serviceToken = "DEV_INTERNAL_SERVICE_TOKEN_CAMBIAR";

        services.AddHttpClient(InventoryHttpClient.HttpClientName, client =>
        {
            client.BaseAddress = BuildBaseAddress(configuration["InventoryApi:BaseUrl"], "http://ms-inventory:8002/");
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.TryAddWithoutValidation(
                LurinSmart.Persistence.InternalServiceTokenConstants.HeaderName, serviceToken);
        });
        services.AddScoped<IInventoryClient, InventoryHttpClient>();

        services.AddHttpClient(DeliveryHttpClient.HttpClientName, client =>
        {
            client.BaseAddress = BuildBaseAddress(configuration["DeliveryApi:BaseUrl"], "http://ms-delivery:8007/");
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.TryAddWithoutValidation(
                LurinSmart.Persistence.InternalServiceTokenConstants.HeaderName, serviceToken);
        });
        services.AddScoped<IDeliveryClient, DeliveryHttpClient>();

        // Reintenta entregas pendientes cada 30 s con backoff acotado.
        services.AddHostedService<PendingDeliveryRetryWorker>();

        // Reenvía SUNAT y regenera PDF con backoff; el reclamo usa SKIP LOCKED.
        services.AddHostedService<SunatRetryWorker>();

        return services;
    }

    private static Uri BuildBaseAddress(string? configured, string fallback)
    {
        var value = string.IsNullOrWhiteSpace(configured) ? fallback : configured.Trim();
        return new Uri(value.EndsWith('/') ? value : value + "/");
    }
}
