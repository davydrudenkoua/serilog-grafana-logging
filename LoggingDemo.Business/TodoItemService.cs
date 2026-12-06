using LoggingDemo.Business.Abstractions;
using LoggingDemo.Business.Constants;
using LoggingDemo.Business.Dto.TodoItem;
using LoggingDemo.Domain.Exceptions;
using LoggingDemo.Domain.Todo;
using LoggingDemo.Logging.Abstractions;
using Microsoft.Extensions.Logging;

namespace LoggingDemo.Business;

public class TodoItemService(
    ILogger<TodoItemService> _logger,
    ILogContextManager _logContextManager
) : ITodoItemService
{

    public async Task<TodoItem> CreateTodoItemAsync(CreateTodoItemRequest todoItem, CancellationToken cancellationToken = default)
    {
        using (_logContextManager.BeginOperation(Operations.CreateTodoItem))
        {
            if (string.IsNullOrEmpty(todoItem.Title))
                throw new AppValidationException("Invalid todo item title");

            await Task.Delay(500, cancellationToken);

            var newItem = new TodoItem { Id = Guid.NewGuid(), UserId = todoItem.UserId, Title = todoItem.Title, Status = TodoItemStatus.Todo };
            _logger.LogInformation("Todo item {ItemId} created", newItem.Id);

            return newItem;
        }
    }

    public async Task<List<TodoItem>> GetTodoItemsAsync(CancellationToken cancellationToken = default)
    {
        using (_logContextManager.BeginOperation(Operations.GetAllTodoItems))
        {
            _logger.LogInformation("Getting all todo items");

            await Task.Delay(500, cancellationToken);

            return new List<TodoItem>
            {
                new TodoItem { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), Title = "Todo item 1", Status = TodoItemStatus.Todo },
                new TodoItem { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), Title = "Todo item 2", Status = TodoItemStatus.InProgress }
            };
        }
    }

    public async Task<List<TodoItem>> GetTodoItemsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using (_logContextManager.BeginOperation(Operations.GetTodoItemsByUserId))
        {
            _logger.LogInformation("Getting todo items for user {UserId}", userId);

            await Task.Delay(500, cancellationToken);

            throw new Exception("Something went wrong");
        }
    }
}
