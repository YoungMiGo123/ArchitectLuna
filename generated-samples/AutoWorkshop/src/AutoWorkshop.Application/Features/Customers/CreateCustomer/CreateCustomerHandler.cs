using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Customers.CreateCustomer;

public sealed class CreateCustomerHandler : IRequestHandler<CreateCustomerCommand, Result<CreateCustomerResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public CreateCustomerHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<CreateCustomerResult>> Handle(CreateCustomerCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        if (await dbContext.Customers.AnyAsync(x => x.Email == message.Email, cancellationToken))
        {
            return Result<CreateCustomerResult>.Failure(Error.Conflict("Another Customer already has this Email."));
        }

        var entity = new Customer
        {
            Id = Guid.NewGuid(),
            FullName = message.FullName,
            Email = message.Email,
            MobileNumber = message.MobileNumber,
            PreferredContact = message.PreferredContact,
        };
        dbContext.Customers.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateCustomerResult>.Success(new CreateCustomerResult(entity.Id));
        // </architect:region>
    }
}
