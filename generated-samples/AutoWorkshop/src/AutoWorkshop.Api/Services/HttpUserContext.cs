using System.Diagnostics;
using System.Security.Claims;
using AutoWorkshop.Api.Common;
using AutoWorkshop.Application.Common.Abstractions;

namespace AutoWorkshop.Api.Services;

/// <summary>HTTP-backed <see cref="IUserContext"/> — the Application layer only ever sees the abstraction.</summary>
public sealed class HttpUserContext : IUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpUserContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? Email => User?.FindFirstValue(ClaimTypes.Email);

    public IReadOnlyList<string> Roles =>
        User?.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToList() ?? new List<string>();

    public string? CorrelationId =>
        _httpContextAccessor.HttpContext?.Items[CorrelationIdMiddleware.HeaderName] as string
    ?? Activity.Current?.TraceId.ToString();

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;
}
