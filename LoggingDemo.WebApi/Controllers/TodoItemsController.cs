using LoggingDemo.Business.Abstractions;
using LoggingDemo.Business.Dto.TodoItem;
using Microsoft.AspNetCore.Mvc;

namespace LoggingDemo.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TodoItemsController(ITodoItemService todoItemService) : ControllerBase
{

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await todoItemService.GetTodoItemsAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("User/{userId:guid}")]
    public async Task<IActionResult> GetByUserId(Guid userId, CancellationToken cancellationToken)
    {
        var result = await todoItemService.GetTodoItemsByUserIdAsync(userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateTodoItemRequest request, CancellationToken cancellationToken)
    {
        var result = await todoItemService.CreateTodoItemAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
