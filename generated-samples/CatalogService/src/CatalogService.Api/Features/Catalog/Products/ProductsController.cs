using CatalogService.Common.Results;
using CatalogService.Features.Catalog.Products.CreateProduct;
using CatalogService.Features.Catalog.Products.CreateProduct.Contracts;
using CatalogService.Features.Catalog.Products.DeleteProduct;
using CatalogService.Features.Catalog.Products.FindBySku;
using CatalogService.Features.Catalog.Products.FindBySku.Contracts;
using CatalogService.Features.Catalog.Products.GetAllProducts;
using CatalogService.Features.Catalog.Products.GetAllProducts.Contracts;
using CatalogService.Features.Catalog.Products.GetProductById;
using CatalogService.Features.Catalog.Products.GetProductById.Contracts;
using CatalogService.Features.Catalog.Products.UpdateProduct;
using CatalogService.Features.Catalog.Products.UpdateProduct.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace CatalogService.Features.Catalog.Products;

/// <summary>
/// Every command and query under /api/v1/catalog/products. Validation runs in the
/// dispatcher pipeline and failures come back as RFC 7807 Problem Details (400).
/// </summary>
[ApiController]
[Route("api/v1/catalog/[controller]")]
public sealed class ProductsController : ControllerBase
{
    private readonly IMessageBus _bus;

    public ProductsController(IMessageBus bus)
    {
        _bus = bus;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateProductResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateProduct(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await _bus.InvokeAsync<Result<CreateProductResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/v1/catalog/products/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UpdateProductResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateProduct(Guid id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await _bus.InvokeAsync<Result<UpdateProductResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteProduct(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bus.InvokeAsync<Result<DeleteProductResult>>(new DeleteProductCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetProductByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetProductById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bus.InvokeAsync<Result<GetProductByIdResult>>(new GetProductByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<global::CatalogService.Responses.PagedResponse<GetAllProductsResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllProducts([FromQuery] GetAllProductsQuery query, CancellationToken cancellationToken)
    {
        var result = await _bus.InvokeAsync<Result<PagedResult<GetAllProductsResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new global::CatalogService.Responses.PagedResponse<GetAllProductsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

    [HttpGet("find-by-sku")]
    [ProducesResponseType(typeof(ApiResponse<FindBySkuResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> FindBySku([FromQuery] FindBySkuQuery query, CancellationToken cancellationToken)
    {
        var result = await _bus.InvokeAsync<Result<FindBySkuResult>>(query, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }
}
