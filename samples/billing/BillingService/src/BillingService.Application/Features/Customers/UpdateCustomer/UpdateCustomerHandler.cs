using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Customers.UpdateCustomer;

public sealed class UpdateCustomerHandler : IRequestHandler<UpdateCustomerCommand, Result<UpdateCustomerResult>>
{

    private readonly IInMemoryStore store;

    public UpdateCustomerHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<UpdateCustomerResult>> Handle(UpdateCustomerCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Customer>(message.Id);
        if (entity is null)
        {
            return Result<UpdateCustomerResult>.Failure(Error.NotFound($"Customer '{message.Id}' was not found."));
        }

        entity.Name = message.Name;
        entity.Email = message.Email;
        store.Save(entity.Id, entity);
        return Result<UpdateCustomerResult>.Success(new UpdateCustomerResult(entity.Id));
        // </architect:region>
    }
}
