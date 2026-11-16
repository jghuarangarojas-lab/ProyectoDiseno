using LurinSmart.Persistence;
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
using MsCommercial.Infrastructure.Storage;
using MsCommercial.Infrastructure.Sunat;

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

        services.AddScoped<ICajaTurnoRepository, CajaTurnoRepository>();
        services.AddScoped<IVentaRepository, VentaRepository>();
        services.AddScoped<IComprobanteRepository, ComprobanteRepository>();

        services.AddSingleton<IUblDocumentGenerator, UblDocumentGenerator>();
        services.AddSingleton<IReceiptPdfGenerator, QuestPdfReceiptGenerator>();
        services.AddSingleton<ISunatBillingService, MockSunatBillingService>();
        services.AddSingleton<IReceiptStorage, LocalReceiptStorage>();
        services.AddSingleton<IQrCodeGenerator, QrCodeGenerator>();
        services.AddSingleton<IProductPriceProvider, ConfiguredProductPriceProvider>();

        services.AddHttpClient(InventoryHttpClient.HttpClientName, client =>
        {
            client.BaseAddress = BuildBaseAddress(configuration["InventoryApi:BaseUrl"], "http://ms-inventory:8002/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<IInventoryClient, InventoryHttpClient>();

        services.AddHttpClient(DeliveryHttpClient.HttpClientName, client =>
        {
            client.BaseAddress = BuildBaseAddress(configuration["DeliveryApi:BaseUrl"], "http://ms-delivery:8007/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<IDeliveryClient, DeliveryHttpClient>();

        return services;
    }

    private static Uri BuildBaseAddress(string? configured, string fallback)
    {
        var value = string.IsNullOrWhiteSpace(configured) ? fallback : configured.Trim();
        return new Uri(value.EndsWith('/') ? value : value + "/");
    }
}
