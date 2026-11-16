using Microsoft.Extensions.DependencyInjection;
using MsServices.Application.Interfaces.Services;
using MsServices.Application.Services;

namespace MsServices.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IServicioCatalogoService, ServicioCatalogoService>();
        services.AddScoped<IProyectoService, ProyectoService>();
        services.AddScoped<ICitaService, CitaService>();
        return services;
    }
}
