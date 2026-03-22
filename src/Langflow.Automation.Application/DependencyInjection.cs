using Langflow.Automation.Application.Automation.Flows;
using Langflow.Automation.Application.Common.Behaviors;
using Langflow.Automation.Domain.Flows;
using FluentValidation;
using Mapster;
using MapsterMapper;
using Langflow.Automation.Application.UseCases;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Langflow.Automation.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddAutomationApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            configuration.AddOpenBehavior(typeof(RequestLoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        var mapsterConfig = TypeAdapterConfig.GlobalSettings;
        mapsterConfig.NewConfig<AutomationFlow, FlowDto>();
        services.AddSingleton(mapsterConfig);
        services.AddScoped<IMapper, ServiceMapper>();

        services.AddScoped<FlowAutomationService>();
        services.AddScoped<AutomationJobsService>();
        return services;
    }
}
