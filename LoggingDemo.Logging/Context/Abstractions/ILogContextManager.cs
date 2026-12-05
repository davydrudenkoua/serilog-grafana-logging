namespace LoggingDemo.Logging.Context.Abstractions;

public interface ILogContextManager
{
    IDisposable PushProperty(string name, object? value);
    void SetOperation(string operation);
}
