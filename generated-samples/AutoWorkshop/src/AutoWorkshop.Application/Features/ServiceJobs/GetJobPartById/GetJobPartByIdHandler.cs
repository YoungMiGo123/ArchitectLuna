using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetJobPartById;

public sealed class GetJobPartByIdHandler : IRequestHandler<GetJobPartByIdQuery, Result<GetJobPartByIdResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetJobPartByIdHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<GetJobPartByIdResult>> Handle(GetJobPartByIdQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.JobParts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetJobPartByIdResult>.Failure(Error.NotFound($"JobPart '{message.Id}' was not found."));
        }

        return Result<GetJobPartByIdResult>.Success(new GetJobPartByIdResult(entity.Id, entity.ServiceJobId, entity.PartId, entity.Quantity, entity.UnitPriceCents));
        // </architect:region>
    }
}
