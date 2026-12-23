using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Mechanics.GetTechnicianById;

public sealed class GetTechnicianByIdHandler : IRequestHandler<GetTechnicianByIdQuery, Result<GetTechnicianByIdResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetTechnicianByIdHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<GetTechnicianByIdResult>> Handle(GetTechnicianByIdQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Technicians.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetTechnicianByIdResult>.Failure(Error.NotFound($"Technician '{message.Id}' was not found."));
        }

        return Result<GetTechnicianByIdResult>.Success(new GetTechnicianByIdResult(entity.Id, entity.FullName, entity.HourlyRateCents));
        // </architect:region>
    }
}
