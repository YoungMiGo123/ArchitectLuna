using InventoryService.Application.Common.Results;
using Mediator;


namespace InventoryService.Application.Features.Stock.FindLowStock;

public sealed class FindLowStockHandler : IRequestHandler<FindLowStockQuery, Result<FindLowStockResult>>
{

    public async ValueTask<Result<FindLowStockResult>> Handle(FindLowStockQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
