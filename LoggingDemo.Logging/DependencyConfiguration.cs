using LoggingDemo.Logging.Constants;
using LoggingDemo.Logging.Context;
using LoggingDemo.Logging.Context.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Formatting.Compact;
using Serilog.Formatting.Json;

namespace LoggingDemo.Logging;

public static class DependencyConfiguration
{
    public static void CreateBootstrapLogger()
    {
        Log.Logger = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .WriteTo.Console(new JsonFormatter(renderMessage: true))
            .CreateBootstrapLogger();
    }

    public static IServiceCollection AddLoggingServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSerilog((serviceProvider, loggerConfiguration) =>
        {
            loggerConfiguration
                .ReadFrom.Configuration(configuration)
                .ReadFrom.Services(serviceProvider)
                .Enrich.FromLogContext()
                .WriteTo.Console(new RenderedCompactJsonFormatter());
        });

        services.AddScoped<IOperationContext, OperationContext>();
        services.AddScoped<ILogContextManager, SerilogLogContextManager>();

        return services;
    }

    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
    {
        return app.UseSerilogRequestLogging(options =>
        {
            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                var operation = httpContext.RequestServices.GetService<IOperationContext>()?.Operation;

                if (operation is not null)
                {
                    diagnosticContext.Set(LoggingProperties.Operation, operation);
                }
            };
        });
    }
}
