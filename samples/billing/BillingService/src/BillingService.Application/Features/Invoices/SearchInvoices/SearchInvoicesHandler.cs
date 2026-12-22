using BillingService.Application.Common.Results;
using Mediator;


namespace BillingService.Application.Features.Invoices.SearchInvoices;

public sealed class SearchInvoicesHandler : IRequestHandler<SearchInvoicesQuery, Result<SearchInvoicesResult>>
{

    public async ValueTask<Result<SearchInvoicesResult>> Handle(SearchInvoicesQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
