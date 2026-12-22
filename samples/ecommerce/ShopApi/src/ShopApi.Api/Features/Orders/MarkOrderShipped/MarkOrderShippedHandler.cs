using Mediator;

using ShopApi.Common.Results;


namespace ShopApi.Features.Orders.MarkOrderShipped;

public sealed class MarkOrderShippedHandler : IRequestHandler<MarkOrderShippedCommand, Result<MarkOrderShippedResult>>
{

    public async ValueTask<Result<MarkOrderShippedResult>> Handle(MarkOrderShippedCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
