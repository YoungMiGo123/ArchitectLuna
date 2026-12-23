using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Customers.DeleteCustomer;

public sealed class DeleteCustomerHandler : IRequestHandler<DeleteCustomerCommand, Result<DeleteCustomerResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public DeleteCustomerHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<DeleteCustomerResult>> Handle(DeleteCustomerCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Customers.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteCustomerResult>.Failure(Error.NotFound($"Customer '{message.Id}' was not found."));
        }

        if (await dbContext.Vehicles.AnyAsync(x => x.CustomerId == message.Id, cancellationToken))
        {
            return Result<DeleteCustomerResult>.Failure(Error.Conflict($"Customer '{message.Id}' is still used by Vehicle."));
        }

        dbContext.Customers.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteCustomerResult>.Success(new DeleteCustomerResult(message.Id));
        // </architect:region>
    }
}
