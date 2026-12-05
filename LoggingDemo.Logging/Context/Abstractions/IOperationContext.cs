namespace LoggingDemo.Logging.Context.Abstractions;

public interface IOperationContext
{
    Guid OperationId { get; set; }
    string? Operation { get; set; }
}
