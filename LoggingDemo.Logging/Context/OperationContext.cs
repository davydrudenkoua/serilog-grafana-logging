using LoggingDemo.Logging.Abstractions;

namespace LoggingDemo.Logging.Context;

internal sealed class OperationContext : IOperationContext
{
    public Guid OperationId { get; set; }
    public string? Operation { get; set; }
    public string? Request { get; set; }
}
