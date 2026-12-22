using Mediator;

using ShopApi.Common.Results;


namespace ShopApi.Features.Catalog.SearchProducts;

public sealed class SearchProductsHandler : IRequestHandler<SearchProductsQuery, Result<SearchProductsResult>>
{

    public async ValueTask<Result<SearchProductsResult>> Handle(SearchProductsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
