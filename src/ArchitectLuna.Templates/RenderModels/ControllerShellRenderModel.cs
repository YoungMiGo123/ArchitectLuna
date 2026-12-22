namespace ArchitectLuna.Templates.RenderModels;

/// <summary>
/// Rendered by ControllerShell.cs.sbn: the attribute-carrying part of a route group's partial
/// controller. Every operation in the group emits this same file (same path, same content), and
/// its own action as a separate partial part, so generation stays one operation at a time.
/// </summary>
public sealed class ControllerShellRenderModel
{
    public required string Namespace { get; init; }

    public required string ControllerName { get; init; }

    /// <summary>Namespace to "using" for the dispatcher type (e.g. "Mediator", "Wolverine").</summary>
    public required string DispatcherUsing { get; init; }

    /// <summary>Dispatcher injected through the controller's constructor (e.g. "ISender", "IMessageBus").</summary>
    public required string DispatcherType { get; init; }

    /// <summary>Its field name, used by every action's dispatch call (e.g. "sender", "bus").</summary>
    public required string DispatcherParam { get; init; }

    /// <summary>Class-level route template, e.g. "api/billing/[controller]".</summary>
    public required string RouteTemplate { get; init; }
}
