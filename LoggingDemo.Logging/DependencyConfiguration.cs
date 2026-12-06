using LoggingDemo.Logging.Abstractions;
using LoggingDemo.Logging.Abstractions.Constants;
using LoggingDemo.Logging.Context;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Serilog.Sinks.OpenTelemetry;

namespace LoggingDemo.Logging;

public static class DependencyConfiguration
{
    public static void CreateBootstrapLogger()
    {
        Log.Logger = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .WriteTo.Console(new RenderedCompactJsonFormatter())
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

            var otlpLogsEndpoint = configuration["Otlp:LogsEndpoint"];

            if (!string.IsNullOrWhiteSpace(otlpLogsEndpoint))
            {
                loggerConfiguration.WriteTo.OpenTelemetry(options =>
                {
                    options.Endpoint = null;
                    options.LogsEndpoint = otlpLogsEndpoint;
                    options.Protocol = OtlpProtocol.HttpProtobuf;
                    options.ResourceAttributes = new Dictionary<string, object>
                    {
                        ["service.name"] = configuration["Otlp:ServiceName"] ?? "loggingdemo-api"
                    };
                });
            }
        });

        services.AddScoped<IOperationContext, OperationContext>();
        services.AddScoped<ILogContextManager, SerilogLogContextManager>();

        return services;
    }

    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
    {
        return app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate =
                "HTTP {RequestMethod:l} {RequestPath:l} responded {StatusCode} in {Elapsed:0.0000} ms";

            options.GetLevel = (_, _, _) => LogEventLevel.Information;

            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                var operation = httpContext.RequestServices.GetService<IOperationContext>()?.Operation;

                if (operation is not null)
                {
                    diagnosticContext.Set(LogProperties.Operation, operation);
                }
            };
        });
    }
}
