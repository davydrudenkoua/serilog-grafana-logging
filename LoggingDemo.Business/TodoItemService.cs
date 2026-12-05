using LoggingDemo.Business.Abstractions;
using LoggingDemo.Business.Constants;
using LoggingDemo.Business.Dto.TodoItem;
using LoggingDemo.Business.Exceptions;
using LoggingDemo.Domain.Todo;
using LoggingDemo.Logging.Constants;
using LoggingDemo.Logging.Context.Abstractions;
using Microsoft.Extensions.Logging;
using System.Data.SqlTypes;

namespace LoggingDemo.Business;

public class TodoItemService(
    ILogger<TodoItemService> _logger,
    ILogContextManager _logContextManager
) : ITodoItemService
{

    public async Task<TodoItem> CreateTodoItemAsync(CreateTodoItemRequest todoItem, CancellationToken cancellationToken = default)
    {
        _logContextManager.SetOperation(Operations.CreateTodoItem);
        using (_logContextManager.PushProperty(LoggingProperties.Operation, Operations.CreateTodoItem))
        {
            if (string.IsNullOrEmpty(todoItem.Title))
                throw new AppValidationException("Invalid todo item title");

            await Task.Delay(1000);
            _logger.LogInformation("Todo item {ItemId} created", Guid.NewGuid());

            return new TodoItem { Title = todoItem.Title, Status = TodoItemStatus.Todo };
        }
    }

    public async Task<List<TodoItem>> GetTodoItemsAsync(CancellationToken cancellationToken = default)
    {
        _logContextManager.SetOperation(Operations.GetAllTodoItems);
        using (_logContextManager.PushProperty(LoggingProperties.Operation, Operations.GetAllTodoItems))
        {
            _logger.LogInformation("Started getting all todo items");
            await Task.Delay(500);
            throw new Exception("I dont feel so good");
            return new List<TodoItem>
            {
                new TodoItem { Title = "Todo item 1", Status = TodoItemStatus.Todo },
                new TodoItem { Title = "Todo item 2", Status = TodoItemStatus.InProgress }
            };
        }
    }

    public Task<List<TodoItem>> GetTodoItemsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
