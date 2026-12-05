using LoggingDemo.Business.Exceptions;
using LoggingDemo.Logging.Constants;
using LoggingDemo.Logging.Context.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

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
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            using (PushOperation(operationContext, logContextManager))
            {
                await HandleExceptionAsync(context, ex);
            }
        }
    }

    private static IDisposable? PushOperation(IOperationContext operationContext, ILogContextManager logContextManager)
    {
        return operationContext.Operation is null
            ? null
            : logContextManager.PushProperty(LoggingProperties.Operation, operationContext.Operation);
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        ProblemDetails problem;

        if (exception is AppValidationException)
        {
            _logger.LogWarning(
                exception,
                "Validation failed for {RequestMethod} {RequestPath}",
                context.Request.Method,
                context.Request.Path
            );

            problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = exception.Message
            };
        }
        else
        {
            _logger.LogError(exception, "Unhandled exception for {RequestMethod} {RequestPath}",
                context.Request.Method, context.Request.Path);

            problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred"
            };
        }

        problem.Instance = context.Request.Path;

        context.Response.Clear();
        context.Response.StatusCode = problem.Status!.Value;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }
}
