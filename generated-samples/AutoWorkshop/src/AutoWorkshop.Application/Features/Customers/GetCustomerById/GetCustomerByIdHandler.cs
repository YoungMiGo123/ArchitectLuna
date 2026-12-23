using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Customers.GetCustomerById;

public sealed class GetCustomerByIdHandler : IRequestHandler<GetCustomerByIdQuery, Result<GetCustomerByIdResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetCustomerByIdHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<GetCustomerByIdResult>> Handle(GetCustomerByIdQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Customers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetCustomerByIdResult>.Failure(Error.NotFound($"Customer '{message.Id}' was not found."));
        }

        return Result<GetCustomerByIdResult>.Success(new GetCustomerByIdResult(entity.Id, entity.FullName, entity.Email, entity.MobileNumber, entity.PreferredContact));
        // </architect:region>
    }
}
