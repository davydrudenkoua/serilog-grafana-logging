using LoggingDemo.Logging.Abstractions;
using LoggingDemo.Logging.Abstractions.Constants;
using Serilog.Context;

namespace LoggingDemo.Logging.Context;

internal sealed class SerilogLogContextManager(IOperationContext operationContext) : ILogContextManager
{
    public IDisposable PushProperty(string name, object? value)
        => LogContext.PushProperty(name, value);

    public IDisposable BeginOperation(string operation)
    {
        operationContext.Operation = operation;
        return LogContext.PushProperty(LogProperties.Operation, operation);
    }
}
