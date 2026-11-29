using LurinSmart.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MsDelivery.Application.Abstractions;
using MsDelivery.Application.Validation;
using MsDelivery.Domain.Abstractions;
using MsDelivery.Infrastructure.Clients;
using MsDelivery.Infrastructure.Pdf;
using MsDelivery.Infrastructure.Persistence;
using MsDelivery.Infrastructure.Persistence.Repositories;
using MsDelivery.Infrastructure.Storage;
using MsDelivery.Infrastructure.WhatsApp;

namespace MsDelivery.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LocalFileStorageOptions>(
            configuration.GetSection(LocalFileStorageOptions.SectionName));

        services.Configure<WhatsAppOptions>(
            configuration.GetSection(WhatsAppOptions.SectionName));

        services.Configure<PodUploadOptions>(
            configuration.GetSection(PodUploadOptions.SectionName));

        services.AddDatabaseFailover(configuration);

        services.AddDbContext<DeliveryDbContext>((provider, options) =>
            options
                .UseNpgsql(
                    provider.GetRequiredService<DatabaseFailoverState>().ActiveConnection,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "delivery"))
                .UseSnakeCaseNamingConvention());

        services.AddScoped<IDeliveryRepository, DeliveryRepository>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IWhatsAppNotificationService, WhatsAppNotificationService>();
        services.AddSingleton<IPodPdfGenerator, QuestPdfPodGenerator>();

        services.AddHttpClient(MetaWhatsAppClient.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddScoped<IWhatsAppClient, MetaWhatsAppClient>();

        var commercialBaseUrl = configuration["CommercialApi:BaseUrl"];
        if (string.IsNullOrWhiteSpace(commercialBaseUrl))
            commercialBaseUrl = "http://ms-commercial:8005/";
        if (!commercialBaseUrl.EndsWith('/'))
            commercialBaseUrl += "/";

        services.AddSingleton<ServiceJwtTokenProvider>();

        services.AddHttpClient<ICommercialClient, CommercialHttpClient>(
            CommercialHttpClient.HttpClientName,
            client =>
            {
                client.BaseAddress = new Uri(commercialBaseUrl, UriKind.Absolute);
                client.Timeout = TimeSpan.FromSeconds(10);
            });

        return services;
    }
}
