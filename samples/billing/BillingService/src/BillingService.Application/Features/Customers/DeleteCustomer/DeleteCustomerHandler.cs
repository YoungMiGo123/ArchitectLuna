using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Customers.DeleteCustomer;

public sealed class DeleteCustomerHandler : IRequestHandler<DeleteCustomerCommand, Result<DeleteCustomerResult>>
{

    private readonly IInMemoryStore store;

    public DeleteCustomerHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<DeleteCustomerResult>> Handle(DeleteCustomerCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Customer>(message.Id);
        if (entity is null)
        {
            return Result<DeleteCustomerResult>.Failure(Error.NotFound($"Customer '{message.Id}' was not found."));
        }

        store.Remove<Customer>(message.Id);
        return Result<DeleteCustomerResult>.Success(new DeleteCustomerResult(message.Id));
        // </architect:region>
    }
}
