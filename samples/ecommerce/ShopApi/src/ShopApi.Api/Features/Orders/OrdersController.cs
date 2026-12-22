using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Orders.CancelOrder;
using ShopApi.Features.Orders.CancelOrder.Contracts;
using ShopApi.Features.Orders.CreateOrder;
using ShopApi.Features.Orders.CreateOrder.Contracts;
using ShopApi.Features.Orders.CreateOrderLine;
using ShopApi.Features.Orders.CreateOrderLine.Contracts;
using ShopApi.Features.Orders.DeleteOrder;
using ShopApi.Features.Orders.DeleteOrderLine;
using ShopApi.Features.Orders.GetAllOrderLines;
using ShopApi.Features.Orders.GetAllOrderLines.Contracts;
using ShopApi.Features.Orders.GetAllOrders;
using ShopApi.Features.Orders.GetAllOrders.Contracts;
using ShopApi.Features.Orders.GetOrderById;
using ShopApi.Features.Orders.GetOrderById.Contracts;
using ShopApi.Features.Orders.GetOrderLineById;
using ShopApi.Features.Orders.GetOrderLineById.Contracts;
using ShopApi.Features.Orders.ListCustomerOrders;
using ShopApi.Features.Orders.ListCustomerOrders.Contracts;
using ShopApi.Features.Orders.MarkOrderShipped;
using ShopApi.Features.Orders.MarkOrderShipped.Contracts;
using ShopApi.Features.Orders.PlaceOrder;
using ShopApi.Features.Orders.PlaceOrder.Contracts;
using ShopApi.Features.Orders.UpdateOrder;
using ShopApi.Features.Orders.UpdateOrder.Contracts;
using ShopApi.Features.Orders.UpdateOrderLine;
using ShopApi.Features.Orders.UpdateOrderLine.Contracts;
using ShopApi.Responses;
using ShopApi.Results;

namespace ShopApi.Features.Orders;

/// <summary>
/// Every command and query of this feature, under /api/orders. Validation runs in the
/// dispatcher pipeline and failures come back as RFC 7807 Problem Details (400).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class OrdersController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateOrderResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateOrder(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await sender.Send(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/orders/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UpdateOrderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateOrder(Guid id, UpdateOrderRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await sender.Send(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteOrder(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteOrderCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

    [HttpPost("order-lines")]
    [ProducesResponseType(typeof(ApiResponse<CreateOrderLineResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateOrderLine(CreateOrderLineRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await sender.Send(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/orders/order-lines/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("order-lines/{id}")]
    [ProducesResponseType(typeof(ApiResponse<UpdateOrderLineResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateOrderLine(Guid id, UpdateOrderLineRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await sender.Send(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpDelete("order-lines/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteOrderLine(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteOrderLineCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

    [HttpPost("place-order")]
    [ProducesResponseType(typeof(ApiResponse<PlaceOrderResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PlaceOrder(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await sender.Send(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/orders/place-order/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("{id}/cancel-order")]
    [ProducesResponseType(typeof(ApiResponse<CancelOrderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CancelOrder(Guid id, CancelOrderRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await sender.Send(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpPut("{id}/mark-order-shipped")]
    [ProducesResponseType(typeof(ApiResponse<MarkOrderShippedResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> MarkOrderShipped(Guid id, MarkOrderShippedRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await sender.Send(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetOrderByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetOrderById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetOrderByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ShopApi.Responses.PagedResponse<GetAllOrdersResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllOrders([FromQuery] GetAllOrdersQuery query, CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return result.ToOkActionResponse(value => new ShopApi.Responses.PagedResponse<GetAllOrdersResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

    [HttpGet("order-lines/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetOrderLineByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetOrderLineById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetOrderLineByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet("order-lines")]
    [ProducesResponseType(typeof(ApiResponse<ShopApi.Responses.PagedResponse<GetAllOrderLinesResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllOrderLines([FromQuery] GetAllOrderLinesQuery query, CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return result.ToOkActionResponse(value => new ShopApi.Responses.PagedResponse<GetAllOrderLinesResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

    [HttpGet("list-customer-orders/{customerId}")]
    [ProducesResponseType(typeof(ApiResponse<ListCustomerOrdersResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ListCustomerOrders(Guid customerId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ListCustomerOrdersQuery(customerId), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }
}
