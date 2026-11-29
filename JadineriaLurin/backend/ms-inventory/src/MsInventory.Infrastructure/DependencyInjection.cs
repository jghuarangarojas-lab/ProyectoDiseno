using LurinSmart.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MsInventory.Application.Abstractions;
using MsInventory.Domain.Abstractions;
using MsInventory.Infrastructure.Hubs;
using MsInventory.Infrastructure.Notifications;
using MsInventory.Infrastructure.Persistence;
using MsInventory.Infrastructure.Persistence.Repositories;
using MsInventory.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace MsInventory.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LocalFileStorageOptions>(
            configuration.GetSection(LocalFileStorageOptions.SectionName));

        services.AddDatabaseFailover(configuration);

        services.AddDbContext<InventoryDbContext>((provider, options) =>
            options
                .UseNpgsql(
                    provider.GetRequiredService<DatabaseFailoverState>().ActiveConnection,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "inventory"))
                .UseSnakeCaseNamingConvention());

        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IStockDeductionStore, StockDeductionStore>();
        services.AddScoped<IInventoryCatalogRepository, InventoryCatalogRepository>();
        services.AddScoped<IInventoryUnitOfWork, InventoryUnitOfWork>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddSingleton<ILowStockNotifier, LowStockNotifier>();
        services.AddSingleton<IInventoryAlertNotifier>(provider =>
            (IInventoryAlertNotifier)provider.GetRequiredService<ILowStockNotifier>());

        return services;
    }
}
