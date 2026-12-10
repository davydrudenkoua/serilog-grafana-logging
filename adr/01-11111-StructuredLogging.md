# Structureed logging implementation

## Status

Proposed

## Context

It is extremely difficult to use and analyze logs without structured logging. <br>
Capabilities we are currently lacking and would like to add:
- Finding logs related to one request or user operation
- Browsing logs from all services in the browser, govern access to them, terminate access when employee leaves the company
- Grouping logs by operation (creating todo item, getting all todo items, etc)
- Finding all error logs and failed requests and analyze them
- Monitoring service health and react to spikes in errors
- Measuring performance and running analytical queries on the data
- Easily identify instance, service name, version and environment looking at the log
## Decision

To achieve our goals we decided to implement structured logging with Serilog exporting structured logs to stdout (console) and over OTLP to Loki with Grafana UI. <br>
We decided to use Grafana and Loki because they can be easily set up on premises/in Docker, free, configurable and provide flexible ways to query the data (Grafana Dashboards, LogQL). Access can be governed with flexible permissions system and with Microsoft access employees with deactivated accounts won't be able to access them.<br>
### Labels
- `service_name`:
    - Each service (executable) will export logs with `service_name` Loki label. <br>
    This label is necessary for Loki to index, query and store logs. Without it Loki would not function optimally - logs from all services and instances would still be accepted but will be merged into one stream/index because of default placeholders (OTLP package puts in `service_name:dotnet` or `service_name:unknown_service` if it is not set) and we will lose the capability to separate logs of different services cheaply. <br>
`environment` label could also be added to separate logs between prod and non-prod.<br>
### Attributes
At this point we only decided to add the following attributes:
- OperationId, Guid
    - Generated for each logical operation
    - For HTTP communication it is passed in X-OperationId header
    - When service-to-service requests are made in scope of one logical operation (creating a todo item), OperationId is passed from one service to another and included in the logs
    - Can be shown to user for them to pass it to support to help in debugging
    - Is used to filter logs by specific logical operations and requests
- Operation, String
    - Non-unique constant describing the operation
    - Used to group logical operation by purpose and type
- Request, String
    - Request path template, f.e. `GET /api/TodoItems/User/{userId:guid}`
- Attributes coming from Serilog/Framework:
    - RequestMethod, RequestPath (the raw path), StatusCode and Elapsed, plus Operation when it was set. There is one of these per request, always at Information level.
    - `exception_type, exception_message, exception_stacktrace` on the Warning log (validation failure) and the Error log (unhandled exception) in ExceptionHandlingMiddleware.
    - Timestamp (@t), Message (@m), Level (@l) and other standard log attributes

## Consequences

After structured logging is implemented we will be able to gather much more data from our logs and use them more effectively. This will make debugging and resolving production incidents easier as well as enable us to monitor our product, identify slow running requests, etc.

## History

09-12-2026, Davyd Rudenko: Created the document