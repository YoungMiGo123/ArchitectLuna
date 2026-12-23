using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.ServiceJobs.CreateServiceJob;

public sealed class CreateServiceJobHandler : IRequestHandler<CreateServiceJobCommand, Result<CreateServiceJobResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public CreateServiceJobHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<CreateServiceJobResult>> Handle(CreateServiceJobCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        if (!await dbContext.Vehicles.AnyAsync(x => x.Id == message.VehicleId, cancellationToken))
        {
            return Result<CreateServiceJobResult>.Failure(Error.Validation($"Vehicle '{message.VehicleId}' was not found."));
        }

        if (message.MechanicId is not null && !await dbContext.Technicians.AnyAsync(x => x.Id == message.MechanicId.Value, cancellationToken))
        {
            return Result<CreateServiceJobResult>.Failure(Error.Validation($"Technician '{message.MechanicId}' was not found."));
        }

        var entity = new ServiceJob
        {
            Id = Guid.NewGuid(),
            VehicleId = message.VehicleId,
            Description = message.Description,
            Notes = message.Notes,
            BookedFor = message.BookedFor,
            LabourCents = message.LabourCents,
            MechanicId = message.MechanicId,
        };
        dbContext.ServiceJobs.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateServiceJobResult>.Success(new CreateServiceJobResult(entity.Id));
        // </architect:region>
    }
}
