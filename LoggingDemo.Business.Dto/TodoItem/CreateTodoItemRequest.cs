namespace LoggingDemo.Business.Dto.TodoItem;

public record CreateTodoItemRequest(Guid UserId, string? Title);
