# LoggingDemo

A small ASP.NET Core (.NET 9) Web API that demonstrates structured logging practices with [Serilog](https://serilog.net/), [Loki](https://grafana.com/oss/loki/) and [Grafana](https://grafana.com/oss/grafana/).

The API manages todo items, but the todo items are only there to produce logs. The service returns hard-coded data, waits with `Task.Delay` to simulate work, and throws exceptions on purpose so that the error path can be shown alongside the normal one.

## What it demonstrates

- **Structured logs, not strings.** Every log uses a message template with named properties, for example `"Todo item {ItemId} created"`, so `ItemId` can be searched as a field and isn't lost inside the text.
- **Two outputs from one logger.** Logs go to the console as compact JSON and are exported over OTLP (OpenTelemetry) to Loki. Grafana reads them from Loki.
- **Correlation properties.** Every log written during a request carries the same set of properties, so you can pull up everything one request did with a single filter:

  | Property | Where it comes from | Example |
  |---|---|---|
  | `OperationId` | The `X-OperationId` request header, or a new GUID if the header is missing. It's echoed back in the response header. | `0d6c1f7e-5b2a-4c43-9a51-8e2f3b7a9c10` |
  | `Request` | HTTP method plus the matched **route template**, so requests to the same endpoint group together whatever their IDs. | `GET /api/TodoItems/User/{userId:guid}` |
  | `Operation` | The business operation, set by the service method. | `GetTodoItemsByUserId` |
  | `trace_id` / `span_id` | The W3C trace context from ASP.NET Core's `Activity`, exported automatically by the OTLP sink. | `97e6d1ecf7843310e0baa88c7a49b082` |

- **One log line per request.** Serilog's request logging writes a single completion event per request with the method, path, status code and elapsed time, and replaces ASP.NET Core's noisier built-in request logs.
- **Consistent error handling.** A middleware turns exceptions into `ProblemDetails` responses:
  - `AppValidationException` becomes a **400** and is logged as a **Warning**.
  - Any other exception becomes a **500** and is logged as an **Error** with the stack trace.
  - Both responses include `operationId` and `traceId`, so a user can quote them to support and you can find the logs for that exact request.
- **Business code doesn't depend on Serilog.** The business layer uses only `ILogger<T>` and a small `ILogContextManager` abstraction. Everything Serilog-specific lives in one project.

## Project structure

| Folder | Purpose |
|---|---|
| `LoggingDemo.WebApi` | The ASP.NET Core host: `Program.cs`, the controller, `appsettings*.json`, and a `.http` file with sample requests. |
| `LoggingDemo.Business` | `TodoItemService`, which writes the business logs and names each operation. |
| `LoggingDemo.Business.Interfaces` | Service interfaces (project and namespace: `LoggingDemo.Business.Abstractions`). |
| `LoggingDemo.Business.Dto` | Request records. |
| `LoggingDemo.Domain` | Entities and `AppValidationException`. |
| `LoggingDemo.Logging.Abstractions` | `IOperationContext`, `ILogContextManager` and the `LogProperties` names. Has no package references. |
| `LoggingDemo.Logging` | All Serilog configuration: bootstrap logger, console and OTLP sinks, request logging. |
| `LoggingDemo.Logging.Api` | HTTP middleware: correlation properties and exception handling (project and namespace: `LoggingDemo.ApiMiddleware`). |
| `grafana/provisioning` | Provisions Loki as Grafana's default data source. |

The middleware runs in this order:

1. `RequestLogPropertiesMiddleware` sets `OperationId` and `Request`.
2. Serilog request logging writes the completion event.
3. `ExceptionHandlingMiddleware` turns exceptions into responses.

The exception handler sits inside the request logger, so the completion event records the final status code (400 or 500), not a crash.

## Running it

You need [Docker](https://www.docker.com/) for Loki and Grafana. To run the API outside Docker, you also need the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).

### Option 1: everything in Docker

```bash
docker compose up -d --build
```

| Service | URL |
|---|---|
| API (Swagger UI) | http://localhost:8080/swagger |
| Grafana | http://localhost:3000 |
| Loki | http://localhost:3100 |

Keep `--build`. Without it, Compose reuses the existing `loggingdemo-api` image and runs old code.

### Option 2: API with `dotnet run`, log backend in Docker

```bash
docker compose up -d loki grafana
dotnet run --project LoggingDemo.WebApi/LoggingDemo.WebApi.csproj --launch-profile http
```

The API listens on http://localhost:5149 and opens the Swagger UI at `/swagger`. `appsettings.json` points the OTLP exporter at `http://localhost:3100/otlp/v1/logs`.

### Stopping

```bash
docker compose down        # keeps the stored logs
docker compose down -v     # also deletes the Loki and Grafana volumes
```

## Producing logs

Open [`LoggingDemo.WebApi/LoggingDemo.WebApi.http`](LoggingDemo.WebApi/LoggingDemo.WebApi.http) in Visual Studio, Rider or VS Code (with the REST Client extension) and send the requests. You can also use the Swagger UI. Each request exercises a different log path:

| Request | Result | What gets logged |
|---|---|---|
| `GET /api/TodoItems` | 200 | Information |
| `GET /api/TodoItems` with an `X-OperationId` header | 200 | Information, with your `OperationId` |
| `POST /api/TodoItems` with a title | 201 | Information with the new `ItemId` |
| `POST /api/TodoItems` with an empty title | 400 | Warning |
| `GET /api/TodoItems/User/{userId}` | 500 | Error with the stack trace (deliberate) |
| `GET /api/DoesNotExist` | 404 | `Request` shows the raw path, because no route matched |

When running in Docker, change `@HostAddress` at the top of the `.http` file to `http://localhost:8080`.

## Viewing logs in Grafana

Open http://localhost:3000, go to **Explore**, and pick the **Loki** data source. Some LogQL queries to try:

```logql
# Everything from the API
{service_name="loggingdemo-api"}

# Everything one request did, using the operationId from a response
{service_name="loggingdemo-api"} | OperationId="0d6c1f7e-5b2a-4c43-9a51-8e2f3b7a9c10"

# Only errors
{service_name="loggingdemo-api"} | detected_level="error"

# All logs for one endpoint, whatever the IDs in the URL
{service_name="loggingdemo-api"} | Request="GET /api/TodoItems/User/{userId:guid}"

# Requests per status code over the last 5 minutes
sum by (StatusCode) (count_over_time({service_name="loggingdemo-api"} | StatusCode != "" [5m]))
```

`service_name` is the only Loki label. Loki stores everything else (`OperationId`, `Operation`, `Request`, `trace_id`, `exception_type` and so on) as structured metadata. That's why those fields are filtered after the `|` and not inside the `{}` selector. Expand a log line in Explore to see all of its fields.

## Configuration

| Setting | Where | Purpose |
|---|---|---|
| `Serilog:MinimumLevel` | `appsettings*.json` | Log levels. The default is `Information`, and `Microsoft.AspNetCore` is raised to `Warning` so that the request logging replaces the framework's own request logs. |
| `Otlp:LogsEndpoint` | `appsettings.json`, overridden in `docker-compose.yaml` | Where to send OTLP logs. Leave it empty to log to the console only. |
| `Otlp:ServiceName` | `appsettings.json` | The `service.name` resource attribute, which becomes the `service_name` label in Loki. |

## Not for production as-is

This setup is meant for running locally:

- Grafana allows anonymous access with the **Admin** role and has its login form disabled.
- Loki runs with its single-node local config and no authentication.
- The API has no authentication.
