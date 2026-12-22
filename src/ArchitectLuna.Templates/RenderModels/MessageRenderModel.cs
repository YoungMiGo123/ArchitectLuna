namespace ArchitectLuna.Templates.RenderModels;

/// <summary>
/// Shared by both the Command/Query record file and the Handler file — the two adapters render
/// this same shape through their own .sbn templates.
/// </summary>
public sealed class MessageRenderModel
{
    public required string Namespace { get; init; }

    /// <summary>
    /// Where the Result pattern types live ("{Application}.Common.Results") — the message file
    /// needs it when the record's base interface names Result&lt;T&gt; (Mediator), and the handler
    /// signature always does.
    /// </summary>
    public required string ResultsNamespace { get; init; }

    public required string MessageName { get; init; }

    public required string HandlerName { get; init; }

    public required string ResultName { get; init; }

    /// <summary>
    /// The type used everywhere the result is referenced as a type argument or return type
    /// (IRequest&lt;T&gt;, Task&lt;T&gt;). Equal to <see cref="ResultName"/> normally, or
    /// "IReadOnlyList&lt;{ResultName}&gt;" for a collection query — <see cref="ResultName"/>
    /// itself always names the single-item record actually declared in this file.
    /// </summary>
    public required string ResultType { get; init; }

    public required IReadOnlyList<MessageFieldRenderModel> Fields { get; init; }

    public required IReadOnlyList<MessageFieldRenderModel> ResultFields { get; init; }

    /// <summary>
    /// Initial content of the handler's protected region — "throw new NotImplementedException();"
    /// when no persistence provider is configured (or this message has no entity link), or real
    /// CRUD statements otherwise. Only used by Handler.cs.sbn; ignored by Message.cs.sbn.
    /// </summary>
    public required string HandlerBody { get; init; }

    /// <summary>Extra using directives the handler body needs (e.g. "Microsoft.EntityFrameworkCore").</summary>
    public required IReadOnlyList<string> HandlerUsings { get; init; }

    /// <summary>
    /// Aliases for entities whose name is also a namespace around the handler ("Equipment = global::...").
    /// Empty for almost every solution.
    /// </summary>
    public IReadOnlyList<string> EntityAliases { get; init; } = Array.Empty<string>();

    /// <summary>
    /// True when the handler needs one dependency injected (a DbContext factory, a session
    /// factory, etc.) — Mediator gets it via constructor injection, Wolverine via an extra static-method
    /// parameter (Wolverine's own convention). Null/false means a parameterless handler.
    /// </summary>
    public bool HasHandlerDependency { get; init; }

    public string? HandlerDependencyType { get; init; }

    public string? HandlerDependencyParam { get; init; }

    /// <summary>CRUD only: the statement that opens the short-lived context, rendered above the protected region.</summary>
    public string? HandlerOpen { get; init; }

    /// <summary>
    /// Wolverine only: the handler opens and saves its own context, so tell Wolverine's transaction
    /// middleware to leave it alone (it refuses to start on a DbContext factory otherwise).
    /// </summary>
    public bool ManagesOwnTransaction { get; init; }

    /// <summary>
    /// A handler someone writes by hand: it also gets a protected region for its own services, and
    /// keeps usings the stub doesn't need yet.
    /// </summary>
    public bool IsBespoke { get; init; }
}
