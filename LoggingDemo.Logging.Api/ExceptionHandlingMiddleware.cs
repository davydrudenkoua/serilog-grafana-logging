using LoggingDemo.Domain.Exceptions;
using LoggingDemo.Logging.Abstractions;
using LoggingDemo.Logging.Abstractions.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace LoggingDemo.ApiMiddleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IOperationContext operationContext,
        ILogContextManager logContextManager)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            using (PushOperation(operationContext, logContextManager))
            {
                _logger.LogInformation("Request aborted by the client");
            }

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            }
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            using (PushOperation(operationContext, logContextManager))
            {
                await HandleExceptionAsync(context, operationContext, ex);
            }
        }
    }

    private static IDisposable? PushOperation(IOperationContext operationContext, ILogContextManager logContextManager)
    {
        return operationContext.Operation is null
            ? null
            : logContextManager.PushProperty(LogProperties.Operation, operationContext.Operation);
    }

    private async Task HandleExceptionAsync(HttpContext context, IOperationContext operationContext, Exception exception)
    {
        ProblemDetails problem;

        switch (exception)
        {
            case AppValidationException appValidationException:
                _logger.LogWarning(exception, "Validation failed");

                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation failed",
                    Detail = exception.Message
                };
                break;
            default:
                _logger.LogError(exception, "Unhandled exception");

                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "An unexpected error occurred"
                };
                break;

        }

        problem.Instance = context.Request.Path;
        problem.Extensions["operationId"] = operationContext.OperationId;
        problem.Extensions["traceId"] = Activity.Current?.TraceId.ToHexString() ?? context.TraceIdentifier;

        context.Response.Clear();
        context.Response.StatusCode = problem.Status!.Value;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }
}
