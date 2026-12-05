using LoggingDemo.Logging.Constants;
using LoggingDemo.Logging.Context.Abstractions;
using Microsoft.AspNetCore.Http;

namespace LoggingDemo.ApiMiddleware;

public class OperationIdMiddleware
{
    public const string HeaderName = "X-OperationId";

    private readonly RequestDelegate _next;

    public OperationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IOperationContext operationContext,
        ILogContextManager logContextManager)
    {
        var operationId = GetOrCreateOperationId(context.Request);
        operationContext.OperationId = operationId;

        using (logContextManager.PushProperty(LoggingProperties.OperationId, operationId))
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[HeaderName] = operationId.ToString();
                return Task.CompletedTask;
            });
            await _next(context);
        }
    }

    private static Guid GetOrCreateOperationId(HttpRequest request)
    {
        var headerValue = request.Headers[HeaderName].ToString();

        return Guid.TryParse(headerValue, out var operationId)
            ? operationId
            : Guid.NewGuid();
    }
}
