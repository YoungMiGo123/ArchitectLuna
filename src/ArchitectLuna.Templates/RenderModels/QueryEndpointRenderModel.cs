namespace ArchitectLuna.Templates.RenderModels;

/// <summary>
/// Rendered by the single shared QueryEndpoint.cs.sbn template for every adapter — the endpoint
/// always maps a minimal-API GET through <c>IEndpointDefinition</c>; only the dispatcher fields
/// vary per adapter (e.g. Mediator's ISender vs Wolverine's IMessageBus).
/// </summary>
public sealed class QueryEndpointRenderModel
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

    public required IReadOnlyList<MessageFieldRenderModel> Params { get; init; }

    public required bool IsSingleRouteParam { get; init; }

    /// <summary>True when a parameter has rules, so a 400 can be a ValidationProblemDetails.</summary>
    public required bool HasValidator { get; init; }

    /// <summary>True for a zero-param query (e.g. GetAll): no message parameter is bound at all.</summary>
    public required bool IsZeroParam { get; init; }

    public string? RouteParamName { get; init; }

    public string? RouteParamType { get; init; }

    /// <summary>Namespace to "using" for the dispatcher type (e.g. "Mediator", "Wolverine").</summary>
    public required string DispatcherUsing { get; init; }

    /// <summary>Dispatcher interface injected into the endpoint delegate (e.g. "ISender", "IMessageBus").</summary>
    public required string DispatcherType { get; init; }

    /// <summary>Parameter name for the injected dispatcher (e.g. "sender", "bus").</summary>
    public required string DispatcherParam { get; init; }

    /// <summary>Full await-able dispatch expression, e.g. "sender.Send(query, cancellationToken)".</summary>
    public required string DispatchCall { get; init; }

    /// <summary>Where the Result pattern types live — the dispatch expression can name Result&lt;T&gt; explicitly (Wolverine's InvokeAsync).</summary>
    public required string ResultsNamespace { get; init; }

    /// <summary>Where the Response DTO lives (the Contracts target's slice namespace).</summary>
    public string? ContractsNamespace { get; init; }

    /// <summary>True when the endpoint references the Response type from a different namespace (Clean Architecture Contracts project).</summary>
    public required bool HasContractsUsing { get; init; }

    /// <summary>
    /// The expression returned when the dispatched Result succeeds or fails — a single
    /// <c>ResultExtensions.ToOkResponse</c> call that wraps success in <c>ApiResponse&lt;T&gt;</c>
    /// and routes failure to <c>ToErrorResponse()</c> — precomputed per query shape (single item
    /// vs collection vs paged mapping) so the template stays dumb.
    /// </summary>
    public required string SuccessExpression { get; init; }

    /// <summary>The response DTO/collection/paged type named in the success ApiResponse&lt;T&gt; Produces() metadata.</summary>
    public required string SuccessResponseType { get; init; }

    /// <summary>OpenAPI tag: the route group, the same name the controllers style gives its controller ("Invoices").</summary>
    public required string Tag { get; init; }
}
