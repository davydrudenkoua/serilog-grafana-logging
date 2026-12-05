using LoggingDemo.Business.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace LoggingDemo.Business;

public static class DependencyConfiguration
{
    public static IServiceCollection AddBusinessServices(this IServiceCollection services)
    {
        services.AddScoped<ITodoItemService, TodoItemService>();
        return services;
    }
}
