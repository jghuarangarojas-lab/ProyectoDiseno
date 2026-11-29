using Microsoft.Extensions.DependencyInjection;
using MsCommercial.Application.Abstractions;
using MsCommercial.Application.Interfaces;
using MsCommercial.Application.Services;

namespace MsCommercial.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Singleton: el semáforo por clave debe compartirse entre peticiones.
        services.AddSingleton<IIdempotencyLocks, InMemoryIdempotencyLocks>();

        services.AddScoped<ICashRegisterService, CashRegisterService>();
        services.AddScoped<ISaleService, SaleService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<ICatalogService, CatalogService>();

        return services;
    }
}
