using LoggingDemo.Business.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace LogginDemo.WebApi.Controllers;

[ApiController]
[Route("[controller]")]
public class TodoItemsController(ITodoItemService todoItemService) : ControllerBase
{

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await todoItemService.GetTodoItemsAsync(cancellationToken);
        return Ok(result);
    }
}
