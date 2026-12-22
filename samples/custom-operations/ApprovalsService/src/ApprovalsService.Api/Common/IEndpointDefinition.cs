namespace ApprovalsService.Api.Common;

/// <summary>
/// Shared endpoint definition pattern: every generated endpoint implements this and is
/// discovered/mapped by MapApiEndpoints(), so adding a feature never edits Program.cs.
/// </summary>
public interface IEndpointDefinition
{
    void Map(IEndpointRouteBuilder app);
}
