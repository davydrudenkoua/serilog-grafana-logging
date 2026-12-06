namespace LoggingDemo.Logging.Abstractions;

public interface IOperationContext
{
    Guid OperationId { get; set; }
    string? Operation { get; set; }
    string? Request { get; set; }
}
