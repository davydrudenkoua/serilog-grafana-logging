using LoggingDemo.Logging;
using Microsoft.AspNetCore.Builder;

namespace LoggingDemo.ApiMiddleware;

public static class DependencyConfiguration
{
    public static WebApplication UseCustomMiddleware(this WebApplication app)
    {
        app.UseMiddleware<RequestLogPropertiesMiddleware>();
        app.UseRequestLogging();
        app.UseMiddleware<ExceptionHandlingMiddleware>();

        return app;
    }
}
