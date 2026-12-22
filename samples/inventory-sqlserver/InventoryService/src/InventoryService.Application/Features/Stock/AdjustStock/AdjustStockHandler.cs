using InventoryService.Application.Common.Results;
using Mediator;


namespace InventoryService.Application.Features.Stock.AdjustStock;

public sealed class AdjustStockHandler : IRequestHandler<AdjustStockCommand, Result<AdjustStockResult>>
{

    public async ValueTask<Result<AdjustStockResult>> Handle(AdjustStockCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
