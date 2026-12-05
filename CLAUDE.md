# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

.NET 9 (`net9.0`) solution using the XML solution format (`LoggingDemo.slnx`). Run from the repo root:

```bash
dotnet build LoggingDemo.slnx
dotnet run --project LogginDemo.WebApi/LoggingDemo.WebApi.csproj --launch-profile http   # http://localhost:5149
```

`LogginDemo.WebApi/LoggingDemo.WebApi.http` holds sample requests. In Development, the OpenAPI document is served at `/openapi/v1.json`.

There are no test projects and no lint configuration yet.

## Naming gotcha

The WebApi **folder** is spelled `LogginDemo.WebApi` (missing "g"), but the project file inside it is `LoggingDemo.WebApi.csproj`. Existing C# in that project still uses the `LogginDemo.WebApi` namespace, while the default root namespace is now `LoggingDemo.WebApi`. Use the real paths, and keep namespaces consistent within a file.

## Architecture

The solution is layered. Each layer is its own project, and references point inward:

- **LoggingDemo.Domain**: entities and enums (`Todo/TodoItem`, `TodoItemStatus`). No dependencies.
- **LoggingDemo.Business.Dto**: request/response records (e.g. `CreateTodoItemRequest`). No dependencies.
- **LoggingDemo.Business.Interfaces**: service contracts (`ITodoItemService`) that return Domain types and take Dtos.
- **LoggingDemo.Business**: service implementations (`TodoItemService`, currently stubs that throw `NotImplementedException`).
- **LogginDemo.WebApi**: ASP.NET Core controllers host. It references Business.
- **LoggingDemo.Logging**: a new, still-empty class library meant for logging setup. It is **not yet added to `LoggingDemo.slnx`**.

DI convention: each library exposes a static `DependencyConfiguration` class with an `IServiceCollection` extension method (e.g. `AddBusinessServices()`), and the host calls it from `Program.cs`. Follow the same pattern for new layers. Note: `AddBusinessServices()` is not called from `Program.cs` yet.

New projects must be added to `LoggingDemo.slnx` by hand or with `dotnet sln LoggingDemo.slnx add <csproj>`.

## Logging

The goal of this repo is structured logging with Serilog. `Serilog.AspNetCore` 9.0.0 and `Serilog.Sinks.Console` are referenced by the WebApi project. Keep Serilog packages on the 9.x line: the 11.x packages pull in .NET 11 framework dependencies that warn on `net9.0`. Library projects should depend only on `Microsoft.Extensions.Logging.Abstractions` and inject `ILogger<T>`, so they do not reference Serilog directly. Business pins Microsoft.Extensions.* abstractions at 9.0.23.

Use message templates with named properties (`_logger.LogInformation("Creating todo for {UserId}", id)`), not string interpolation, so properties remain structured.
