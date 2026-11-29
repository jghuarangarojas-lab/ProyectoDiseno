using Iot.Application.Interfaces.External;
using Iot.Application.Interfaces.Repositories;
using Iot.Infrastructure.External;
using Iot.Infrastructure.Messaging;
using Iot.Infrastructure.Persistence;
using Iot.Infrastructure.Persistence.Repositories;
using LurinSmart.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Iot.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MqttOptions>(configuration.GetSection(MqttOptions.SectionName));
        services.Configure<IrrigationApiOptions>(configuration.GetSection(IrrigationApiOptions.SectionName));

        services.AddDatabaseFailover(configuration);

        services.AddDbContext<IotDbContext>((provider, options) =>
            options.UseNpgsql(
                provider.GetRequiredService<DatabaseFailoverState>().ActiveConnection,
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "iot")));

        services.AddScoped<IIotDeviceRepository, IotDeviceRepository>();
        services.AddScoped<ITelemetryRepository, TelemetryRepository>();
        services.AddScoped<IDeviceAlertRepository, DeviceAlertRepository>();
        services.AddScoped<IReglaUmbralSectorRepository, ReglaUmbralSectorRepository>();

        var irrigationOptions = configuration.GetSection(IrrigationApiOptions.SectionName).Get<IrrigationApiOptions>()
            ?? new IrrigationApiOptions();

        var serviceToken = configuration["PlatformSecurity:ServiceToken"];
        if (string.IsNullOrWhiteSpace(serviceToken))
            serviceToken = "DEV_INTERNAL_SERVICE_TOKEN_CAMBIAR";

        void ConfigureIrrigationClient(HttpClient client)
        {
            client.BaseAddress = new Uri($"{irrigationOptions.BaseUrl.TrimEnd('/')}/");
            client.Timeout = TimeSpan.FromSeconds(irrigationOptions.TimeoutSeconds);
            client.DefaultRequestHeaders.TryAddWithoutValidation(
                InternalServiceTokenConstants.HeaderName, serviceToken);
        }

        services.AddHttpClient<IIrrigationClient, IrrigationClient>(ConfigureIrrigationClient);
        services.AddHttpClient<IIrrigationTriggerClient, IrrigationTriggerClient>(ConfigureIrrigationClient);
        services.AddHttpClient<IIrrigationSectorCatalog, IrrigationSectorCatalogClient>(ConfigureIrrigationClient);

        services.AddHostedService<MqttTelemetryWorker>();

        return services;
    }
}
