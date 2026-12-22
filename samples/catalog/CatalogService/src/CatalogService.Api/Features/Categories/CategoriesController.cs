using CatalogService.Common.Results;
using CatalogService.Features.Categories.CreateCategory;
using CatalogService.Features.Categories.CreateCategory.Contracts;
using CatalogService.Features.Categories.DeleteCategory;
using CatalogService.Features.Categories.GetAllCategories;
using CatalogService.Features.Categories.GetAllCategories.Contracts;
using CatalogService.Features.Categories.GetCategoryById;
using CatalogService.Features.Categories.GetCategoryById.Contracts;
using CatalogService.Features.Categories.UpdateCategory;
using CatalogService.Features.Categories.UpdateCategory.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CatalogService.Features.Categories;

/// <summary>
/// Every command and query of this feature, under /api/categories. Validation runs in the
/// dispatcher pipeline and failures come back as RFC 7807 Problem Details (400).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class CategoriesController(IMessageBus bus) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateCategoryResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateCategory(CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await bus.InvokeAsync<Result<CreateCategoryResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/categories/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UpdateCategoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateCategory(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await bus.InvokeAsync<Result<UpdateCategoryResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<DeleteCategoryResult>>(new DeleteCategoryCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetCategoryByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetCategoryById(Guid id, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetCategoryByIdResult>>(new GetCategoryByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<CatalogService.Responses.PagedResponse<GetAllCategoriesResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllCategories([FromQuery] GetAllCategoriesQuery query, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllCategoriesResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new CatalogService.Responses.PagedResponse<GetAllCategoriesResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }
}
