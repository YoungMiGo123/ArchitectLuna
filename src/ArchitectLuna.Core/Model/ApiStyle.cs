namespace ArchitectLuna.Core.Model;

/// <summary>
/// How generated HTTP endpoints are hosted. Orthogonal to <see cref="ArchitectModel.Adapter"/>
/// and <see cref="ArchitectModel.Persistence"/>: either style can pair with any adapter/provider,
/// and both produce the identical HTTP surface (same routes, verbs, <c>ApiResponse&lt;T&gt;</c>
/// success envelope and Problem Details failures) — only the hosting mechanism differs.
/// </summary>
public enum ApiStyle
{
    /// <summary>
    /// ASP.NET Core Minimal API: each operation is an <c>IEndpointDefinition</c> discovered and
    /// mapped by <c>MapApiEndpoints()</c>. The default for `new api`.
    /// </summary>
    MinimalApi,

    /// <summary>
    /// Traditional MVC-style controllers: one <c>[ApiController]</c> per feature (resource) with
    /// <c>[Route("api/[controller]")]</c>, holding an action for every command and query of that
    /// feature, discovered by ASP.NET's controller routing.
    /// </summary>
    Controllers,
}
