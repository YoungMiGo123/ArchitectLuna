using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Customers.CreateCustomer;

public sealed class CreateCustomerHandler : IRequestHandler<CreateCustomerCommand, Result<CreateCustomerResult>>
{

    private readonly IInMemoryStore store;

    public CreateCustomerHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<CreateCustomerResult>> Handle(CreateCustomerCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Customer
        {
            Id = Guid.NewGuid(),
            Name = message.Name,
            Email = message.Email,
        };
        store.Save(entity.Id, entity);
        return Result<CreateCustomerResult>.Success(new CreateCustomerResult(entity.Id));
        // </architect:region>
    }
}
