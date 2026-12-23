using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Customers.UpdateCustomer;

public sealed class UpdateCustomerHandler : IRequestHandler<UpdateCustomerCommand, Result<UpdateCustomerResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public UpdateCustomerHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<UpdateCustomerResult>> Handle(UpdateCustomerCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Customers.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateCustomerResult>.Failure(Error.NotFound($"Customer '{message.Id}' was not found."));
        }

        if (await dbContext.Customers.AnyAsync(x => x.Id != message.Id && x.Email == message.Email, cancellationToken))
        {
            return Result<UpdateCustomerResult>.Failure(Error.Conflict("Another Customer already has this Email."));
        }

        entity.FullName = message.FullName;
        entity.Email = message.Email;
        entity.MobileNumber = message.MobileNumber;
        entity.PreferredContact = message.PreferredContact;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateCustomerResult>.Success(new UpdateCustomerResult(entity.Id));
        // </architect:region>
    }
}
