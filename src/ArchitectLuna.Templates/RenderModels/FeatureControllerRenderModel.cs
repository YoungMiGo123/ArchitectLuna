namespace ArchitectLuna.Templates.RenderModels;

/// <summary>
/// Rendered by the shared FeatureController.cs.sbn template for every adapter in the
/// <c>--api-style controllers</c> style: one <c>[ApiController]</c> per route group, holding an
/// action for every command and query of that group. The dispatcher (<c>ISender</c>/<c>IMessageBus</c>) is a primary-constructor
/// parameter, so the adapters' dispatch-call strings (<c>sender.Send(...)</c>,
/// <c>bus.InvokeAsync(...)</c>) work inside every action with a leading underscore (the field).
/// </summary>
public sealed class FeatureControllerRenderModel
{
    public required string Namespace { get; init; }

    /// <summary>The Api project's root namespace.</summary>
    public required string ApiRootNamespace { get; init; }

    /// <summary>The Result-pattern types' namespace.</summary>
    public required string ResultsNamespace { get; init; }

    /// <summary>The controller class name, e.g. "InvoicesController".</summary>
    public required string ControllerName { get; init; }

    /// <summary>The feature's URL prefix, e.g. "/api/invoices" (documentation only; the route comes from the [controller] token).</summary>
    public required string RoutePrefix { get; init; }

    /// <summary>The class-level route, e.g. "api/billing/[controller]".</summary>
    public required string RouteTemplate { get; init; }

    public required string DispatcherUsing { get; init; }

    public required string DispatcherType { get; init; }

    public required string DispatcherParam { get; init; }

    /// <summary>Every operation's message and contracts namespace, distinct and sorted.</summary>
    public required IReadOnlyList<string> Usings { get; init; }

    public required IReadOnlyList<ControllerActionRenderModel> Actions { get; init; }
}

/// <summary>One action of a <see cref="FeatureControllerRenderModel"/>: one command or query.</summary>
public sealed class ControllerActionRenderModel
{
    /// <summary>The operation name, used as the action method name, e.g. "CreateInvoice".</summary>
    public required string MethodName { get; init; }

    /// <summary>The verb attribute with its relative template, e.g. <c>HttpPut("{id}")</c> or <c>HttpPost</c>.</summary>
    public required string HttpAttribute { get; init; }

    /// <summary>Every <c>ProducesResponseType</c> attribute body, success first.</summary>
    public required IReadOnlyList<string> Produces { get; init; }

    /// <summary>The action's parameter list without the trailing CancellationToken, e.g. "Guid id, UpdateInvoiceRequest request".</summary>
    public required string Parameters { get; init; }

    /// <summary>Some parameters have defaults, so the CancellationToken after them needs one too.</summary>
    public bool HasOptionalParameters { get; init; }

    /// <summary>Statements before the dispatch, e.g. "var command = request.ToCommand(id);".</summary>
    public required IReadOnlyList<string> Statements { get; init; }

    public required string DispatchCall { get; init; }

    public required string SuccessExpression { get; init; }
}
