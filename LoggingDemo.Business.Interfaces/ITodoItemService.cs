using LoggingDemo.Business.Dto.TodoItem;
using LoggingDemo.Domain.Todo;

namespace LoggingDemo.Business.Abstractions;

public interface ITodoItemService
{
    Task<List<TodoItem>> GetTodoItemsAsync(CancellationToken cancellationToken = default);
    Task<List<TodoItem>> GetTodoItemsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<TodoItem> CreateTodoItemAsync(CreateTodoItemRequest todoItem, CancellationToken cancellationToken = default);
}
