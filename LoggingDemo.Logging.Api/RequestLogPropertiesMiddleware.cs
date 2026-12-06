using LoggingDemo.Logging.Abstractions;
using LoggingDemo.Logging.Abstractions.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace LoggingDemo.ApiMiddleware;

public class RequestLogPropertiesMiddleware
{
    public const string HeaderName = "X-OperationId";

    private readonly RequestDelegate _next;

    public RequestLogPropertiesMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IOperationContext operationContext,
        ILogContextManager logContextManager)
    {

        var (operationId, requestPath) = GetLogProperties(context);

        operationContext.OperationId = operationId;
        operationContext.Request = requestPath;

        using (logContextManager.PushProperty(LogProperties.OperationId, operationId))
        using (logContextManager.PushProperty(LogProperties.Request, requestPath))
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[HeaderName] = operationId.ToString();
                return Task.CompletedTask;
            });
            await _next(context);
        }
    }

    private static (Guid, string) GetLogProperties(HttpContext context)
    {
        var headerValue = context.Request.Headers[HeaderName].ToString();
        var path = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern?.RawText ?? context.Request.Path.Value;

        if (path is not null && !path.StartsWith('/'))
        {
            path = "/" + path;
        }

        var operationId = Guid.TryParse(headerValue, out var opId) ? opId : Guid.NewGuid();
        var requestPath = $"{context.Request.Method} {path}";

        return (operationId, requestPath);
    }
}
