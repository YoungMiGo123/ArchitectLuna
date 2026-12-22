namespace ArchitectLuna.Templates.RenderModels;

/// <summary>
/// Rendered by the single shared CommandEndpoint.cs.sbn template for every adapter — the
/// endpoint always maps a minimal-API route through <c>IEndpointDefinition</c>; only the
/// dispatcher fields and the Create/Update/Delete shape vary.
/// </summary>
public sealed class CommandEndpointRenderModel
{
    public required string Namespace { get; init; }

    /// <summary>The Api project's root namespace — IEndpointDefinition always lives here.</summary>
    public required string ApiRootNamespace { get; init; }

    /// <summary>
    /// The message/result types' namespace. Always "using"-ed, even when it equals
    /// <see cref="Namespace"/> (vertical slice — a same-namespace using is legal, harmless, and
    /// keeps this template identical across layouts instead of branching on one).
    /// </summary>
    public required string MessageNamespace { get; init; }

    public required string MessageName { get; init; }

    public required string EndpointName { get; init; }

    public required string ResultType { get; init; }

    public required string Route { get; init; }

    /// <summary>Minimal-API mapping method: "MapPost", "MapPut", or "MapDelete".</summary>
    public required string HttpMapMethod { get; init; }

    /// <summary>True for Update/Delete: the route carries a "{id}" segment bound as a Guid.</summary>
    public required bool HasRouteId { get; init; }

    /// <summary>True for a Create/Update/Action with at least one field (besides the route's id): the request carries a JSON body.</summary>
    public required bool HasBody { get; init; }

    /// <summary>True when the command has a validator, so a 400 can be a ValidationProblemDetails.</summary>
    public required bool HasValidator { get; init; }

    /// <summary>Namespace to "using" for the dispatcher type (e.g. "Mediator", "Wolverine").</summary>
    public required string DispatcherUsing { get; init; }

    /// <summary>Dispatcher interface injected into the endpoint delegate (e.g. "ISender", "IMessageBus").</summary>
    public required string DispatcherType { get; init; }

    /// <summary>Parameter name for the injected dispatcher (e.g. "sender", "bus").</summary>
    public required string DispatcherParam { get; init; }

    /// <summary>Full await-able dispatch expression, e.g. "sender.Send(command, cancellationToken)".</summary>
    public required string DispatchCall { get; init; }

    /// <summary>Where the Result pattern types live — the dispatch expression can name Result&lt;T&gt; explicitly (Wolverine's InvokeAsync).</summary>
    public required string ResultsNamespace { get; init; }

    /// <summary>The Request DTO bound from the JSON body; null when <see cref="HasBody"/> is false.</summary>
    public string? RequestName { get; init; }

    /// <summary>Where the Request/Response DTOs live (the Contracts target's slice namespace).</summary>
    public string? ContractsNamespace { get; init; }

    /// <summary>True when the endpoint references Request/Response types from a different namespace (Clean Architecture Contracts project).</summary>
    public required bool HasContractsUsing { get; init; }

    /// <summary>
    /// The expression returned when the dispatched Result succeeds or fails — a single
    /// <c>ResultExtensions</c> call (<c>ToCreatedResponse</c>/<c>ToOkResponse</c>/
    /// <c>ToNoContentResponse</c>) that already wraps success in <c>ApiResponse&lt;T&gt;</c> and
    /// routes failure to <c>ToErrorResponse()</c> — precomputed per operation so status-code
    /// policy (201 Create / 200 Update or Action / 204 Delete) lives in adapter code, not the template.
    /// </summary>
    public required string SuccessExpression { get; init; }

    /// <summary>The response DTO type named in the success ApiResponse&lt;T&gt; Produces() metadata; null for Delete (204, no body).</summary>
    public string? SuccessResponseType { get; init; }

    /// <summary>The success HTTP status code constant, e.g. "StatusCodes.Status201Created".</summary>
    public required string SuccessStatusCode { get; init; }

    /// <summary>OpenAPI tag: the route group, the same name the controllers style gives its controller ("Invoices").</summary>
    public required string Tag { get; init; }
}
