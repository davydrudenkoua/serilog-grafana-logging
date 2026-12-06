# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Purpose

A demo of structured logging in ASP.NET Core with Serilog. Logs are written to the console as compact JSON and shipped over OTLP to Loki, and Grafana is used to view them. The Todo API is a vehicle for producing logs: `TodoItemService` returns hard-coded data, uses `Task.Delay`, and deliberately throws exceptions so that the error path can be demonstrated.

## Commands

This is a .NET 9 (`net9.0`) solution that uses the XML solution format (`LoggingDemo.slnx`). Run these from the repo root:

```bash
dotnet build LoggingDemo.slnx
dotnet run --project LoggingDemo.WebApi/LoggingDemo.WebApi.csproj --launch-profile http   # http://localhost:5149, Swagger UI at /swagger

docker compose up --build            # full stack: api :8080, loki :3100, grafana :3000 (anonymous admin)
docker compose up loki grafana       # only the log backend, for use with `dotnet run` (appsettings.json points OTLP at localhost:3100)
```

The repo has no test projects and no lint configuration. `LoggingDemo.WebApi/LoggingDemo.WebApi.http` has one request for each log path: success, a caller-supplied `X-OperationId`, the deliberate 500, a 201 create, a 400 validation failure and a 404.

To add a new project to the solution, run `dotnet sln LoggingDemo.slnx add <csproj>`. The Dockerfile restores by copying `*/*.csproj`, so every project must be one directory deep.

## Folder, project and namespace names don't match

Use the actual names below and don't guess them from the folder name:

| Folder | Project file | Namespace |
|---|---|---|
| `LoggingDemo.Business.Interfaces` | `LoggingDemo.Business.Abstractions.csproj` | `LoggingDemo.Business.Abstractions` |
| `LoggingDemo.Logging.Api` | `LoggingDemo.ApiMiddleware.csproj` | `LoggingDemo.ApiMiddleware` |

## Architecture

The solution has these layers:
- `Domain` contains entities.
- `Business.Dto` contains request records.
- `Business.Abstractions` contains the service interfaces.
- `Business` contains the service implementations.
- `WebApi` is the ASP.NET Core host.

There are also three cross-cutting projects:
- **LoggingDemo.Logging.Abstractions** has no package references. It defines the scoped `IOperationContext` and `ILogContextManager` interfaces (namespace `LoggingDemo.Logging.Abstractions`) and `LogProperties` (namespace `LoggingDemo.Logging.Abstractions.Constants`). `Business` references only this project, so it doesn't pull in Serilog or ASP.NET Core.
- **LoggingDemo.Logging** owns all of the Serilog configuration. `CreateBootstrapLogger()` sets up a logger for startup. `AddLoggingServices()` configures the console sink and an optional OTLP sink, which is enabled only when `Otlp:LogsEndpoint` is set, and registers the implementations of the two abstractions. `UseRequestLogging()` adds Serilog request logging. `SerilogLogContextManager`, the `ILogContextManager` implementation, wraps `Serilog.Context.LogContext`.
- **LoggingDemo.ApiMiddleware** contains the HTTP middleware. `UseCustomMiddleware()` registers it in this order: `RequestLogPropertiesMiddleware`, then Serilog request logging, then `ExceptionHandlingMiddleware`. The exception handler sits inside the request logger, so the request-completion log records the final status code.

Each library exposes a static `DependencyConfiguration` class with extension methods such as `AddBusinessServices`, `AddLoggingServices` and `UseCustomMiddleware`, and `Program.cs` calls them. Follow the same pattern for new projects.

### Log correlation properties

The property names are defined in `LogProperties`, and they are attached to logs as follows:

- **OperationId**: `RequestLogPropertiesMiddleware` reads a GUID from the `X-OperationId` request header, or creates one if the header is missing. It stores the value in `IOperationContext`, pushes it to `LogContext` for the rest of the request, and echoes it back in the response header.
- **Request**: in the same middleware and scope as OperationId, the method and the matched route template are stored in `IOperationContext.Request` and pushed to `LogContext`. An example value is `GET /api/TodoItems/User/{userId:guid}`. Logging the template rather than the raw path lets requests to the same endpoint be grouped together. The middleware adds a leading `/` when the template lacks one, which is the case for controller attribute routes. When no endpoint matched, for example on a 404 or a Swagger UI request, it logs the raw path instead. This relies on `WebApplication` adding routing implicitly at the start of the pipeline. If `app.UseRouting()` is ever added after `UseCustomMiddleware()`, every request falls back to the raw path. The log key is `Request`, not `RequestPath`, because Serilog's request-completion event already has its own `RequestPath` property that holds the raw path.
- **Operation**: each service method names its business operation, using a constant from `Business/Constants/Operations`, by wrapping its body in:
  ```csharp
  using (_logContextManager.BeginOperation(Operations.X))
  ```
  `BeginOperation` stores the operation in the scoped `IOperationContext` and pushes it to `LogContext` for logs inside the method. Disposing it removes the `LogContext` property but leaves `IOperationContext.Operation` set. That matters because the `LogContext` scope is disposed when an exception propagates out of the method. After that, `ExceptionHandlingMiddleware` and the request-completion log can only get the operation from `IOperationContext`, so each of them re-attaches it from there.

### Error handling

Services throw `AppValidationException`. The middleware maps it to a 400 `ProblemDetails` response and logs a Warning. Any other exception becomes a 500 `ProblemDetails` response and is logged as an Error. Controllers do not catch exceptions.

## Logging conventions

- Use message templates with named properties, such as `_logger.LogInformation("Todo item {ItemId} created", id)`, and never string interpolation.
- Business code injects `ILogger<T>` and `ILogContextManager`. It must not call Serilog APIs directly. Only `LoggingDemo.Logging` references Serilog packages, and `Business` must not reference `LoggingDemo.Logging`, only `LoggingDemo.Logging.Abstractions`.
- Keep the Serilog packages on the versions that target .NET 9, such as `Serilog.AspNetCore` 9.x. Newer major versions pull in framework dependencies for later .NET versions.
- Log levels are configured in the `Serilog` section of `appsettings*.json`. The OTLP settings are `Otlp:LogsEndpoint` and `Otlp:ServiceName`. Docker Compose overrides the endpoint with `http://loki:3100/otlp/v1/logs`.
