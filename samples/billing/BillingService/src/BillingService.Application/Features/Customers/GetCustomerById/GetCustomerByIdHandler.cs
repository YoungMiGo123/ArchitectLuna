using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Customers.GetCustomerById;

public sealed class GetCustomerByIdHandler : IRequestHandler<GetCustomerByIdQuery, Result<GetCustomerByIdResult>>
{

    private readonly IInMemoryStore store;

    public GetCustomerByIdHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<GetCustomerByIdResult>> Handle(GetCustomerByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Customer>(message.Id);
        if (entity is null)
        {
            return Result<GetCustomerByIdResult>.Failure(Error.NotFound($"Customer '{message.Id}' was not found."));
        }

        return Result<GetCustomerByIdResult>.Success(new GetCustomerByIdResult(entity.Id, entity.Name, entity.Email));
        // </architect:region>
    }
}
