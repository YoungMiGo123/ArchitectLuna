using System.Security.Claims;
using InventoryService.Api.Common;
using InventoryService.Application.Common.Abstractions;

namespace InventoryService.Api.Services;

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
        _httpContextAccessor.HttpContext?.Items[CorrelationIdMiddleware.HeaderName] as string;

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;
}
