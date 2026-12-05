using LoggingDemo.Logging.Constants;
using LoggingDemo.Logging.Context.Abstractions;
using Serilog.Context;

namespace LoggingDemo.Logging.Context;

internal sealed class SerilogLogContextManager(IOperationContext operationContext) : ILogContextManager
{
    public IDisposable PushProperty(string name, object? value)
        => LogContext.PushProperty(name, value);

    public void SetOperation(string operation)
        => operationContext.Operation = operation;
}
