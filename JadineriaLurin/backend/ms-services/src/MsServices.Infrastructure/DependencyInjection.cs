using LurinSmart.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MsServices.Application.Abstractions;
using MsServices.Application.Interfaces.External;
using MsServices.Domain.Abstractions;
using MsServices.Infrastructure.Integrations;
using MsServices.Infrastructure.Pdf;
using MsServices.Infrastructure.Persistence;
using MsServices.Infrastructure.Persistence.Repositories;
using MsServices.Infrastructure.Storage;

namespace MsServices.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<LocalFileStorageOptions>(
            configuration.GetSection(LocalFileStorageOptions.SectionName));
        services.Configure<ContractPdfOptions>(
            configuration.GetSection(ContractPdfOptions.SectionName));
        services.Configure<InventoryOptions>(
            configuration.GetSection(InventoryOptions.SectionName));

        services.AddDatabaseFailover(configuration);

        services.AddDbContext<ServicesDbContext>((provider, options) =>
            options
                .UseNpgsql(
                    provider.GetRequiredService<DatabaseFailoverState>().ActiveConnection,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "services"))
                .UseSnakeCaseNamingConvention());

        services.AddScoped<IServicioCatalogoRepository, ServicioCatalogoRepository>();
        services.AddScoped<IProyectoPaisajismoRepository, ProyectoPaisajismoRepository>();
        services.AddScoped<ICitaMantenimientoRepository, CitaMantenimientoRepository>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IContractPdfService, ContractPdfService>();

        var inventoryOptions = configuration.GetSection(InventoryOptions.SectionName)
                .Get<InventoryOptions>()
            ?? new InventoryOptions();

        services.AddHttpClient<IInventoryPriceClient, InventoryPriceClient>(
            InventoryPriceClient.HttpClientName,
            client =>
            {
                client.BaseAddress = new Uri(inventoryOptions.BaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(Math.Max(1, inventoryOptions.TimeoutSeconds));
            });

        return services;
    }
}
