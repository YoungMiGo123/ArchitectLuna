namespace ArchitectLuna.Core.Generation;

/// <summary>
/// Everything a messaging adapter needs to splice a persistence provider's logic into a
/// generated handler: the statements themselves, the one dependency the handler needs injected
/// (a DbContext factory, a session factory, etc.), and any extra usings.
///
/// Exactly one dependency is supported by design — Mediator handlers get it constructor-injected,
/// Wolverine handlers get it as an extra static-method parameter (Wolverine's own convention);
/// both need "one thing to plumb through," not an arbitrary DI graph, to keep generated code
/// simple. A provider needing more than that should expose its own composed service instead of
/// asking handlers to take multiple raw dependencies.
///
/// The dependency is a factory, never a live context: <see cref="Open"/> turns the expression that
/// names it (<c>_dbContextFactory</c> or <c>dbContextFactory</c>) into the statement that opens a
/// short-lived context. In a CRUD handler that statement goes above the protected region, so a body only
/// ever sees the open context. In a bespoke one it is the first line of the stub, inside the region:
/// a region written before bespoke handlers had storage may already open its own.
/// </summary>
public sealed record HandlerBinding(
    string Body,
    string? DependencyType,
    string? DependencyParam,
    IReadOnlyList<string> Usings,
    Func<string, string>? Open = null)
{
    /// <summary>
    /// <c>Name = Namespace.Name</c> for each entity whose name is also a namespace around the handler
    /// (<see cref="Generation.EntityAliases"/>). They must come after the file's namespace line.
    /// </summary>
    public IReadOnlyList<string> EntityAliases { get; init; } = Array.Empty<string>();

    public const string Stub = "throw new NotImplementedException();";

    public static HandlerBinding NotImplemented() => new(Stub, null, null, Array.Empty<string>());

    /// <summary>This binding with <see cref="Open"/> (given the dependency's name) moved into the body.</summary>
    public HandlerBinding OpenedInBody(string dependencyExpression) =>
        Open is null ? this : this with { Body = $"{Open(dependencyExpression)}\n\n{Body}", Open = null };
}
