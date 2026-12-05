namespace LoggingDemo.Domain.Todo;

public class TodoItem
{
    Guid UserId { get; set; }
    public required string Title { get; set; }
    public TodoItemStatus Status { get; set; }
}
