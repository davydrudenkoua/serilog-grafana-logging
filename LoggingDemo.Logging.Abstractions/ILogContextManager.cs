namespace LoggingDemo.Logging.Abstractions;

public interface ILogContextManager
{
    IDisposable PushProperty(string name, object? value);
    IDisposable BeginOperation(string operation);
}
