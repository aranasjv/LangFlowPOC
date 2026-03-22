using Langflow.Automation.Application.Abstractions;
using Langflow.Automation.Infrastructure.Configuration;
using Langflow.Automation.Infrastructure.Gateways;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Langflow.Automation.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAutomationInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LangflowGatewayOptions>(configuration.GetSection(LangflowGatewayOptions.SectionName));

        services.AddHttpClient<ILangflowFlowGateway, LangflowFlowGateway>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptionsMonitor<LangflowGatewayOptions>>().CurrentValue;

            if (Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseAddress))
            {
                client.BaseAddress = baseAddress;
            }

            client.Timeout = TimeSpan.FromSeconds(60);
        }).ConfigurePrimaryHttpMessageHandler(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptionsMonitor<LangflowGatewayOptions>>().CurrentValue;
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.GZip |
                                         System.Net.DecompressionMethods.Deflate |
                                         System.Net.DecompressionMethods.Brotli
            };

            if (!options.VerifySsl)
            {
                handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
            }

            return handler;
        });

        return services;
    }
}
