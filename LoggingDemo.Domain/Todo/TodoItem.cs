namespace LoggingDemo.Domain.Todo;

public class TodoItem
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string Title { get; set; }
    public TodoItemStatus Status { get; set; }
}
