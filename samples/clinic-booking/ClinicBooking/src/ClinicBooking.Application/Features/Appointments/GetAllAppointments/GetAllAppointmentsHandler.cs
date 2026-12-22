using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Appointments.GetAllAppointments;

public sealed class GetAllAppointmentsHandler : IRequestHandler<GetAllAppointmentsQuery, Result<PagedResult<GetAllAppointmentsResult>>>
{

    private readonly IClinicBookingDbContext dbContext;

    public GetAllAppointmentsHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<PagedResult<GetAllAppointmentsResult>>> Handle(GetAllAppointmentsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Appointments.LongCountAsync(cancellationToken);
        var entities = await dbContext.Appointments.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllAppointmentsResult(entity.Id, entity.PatientId, entity.PractitionerId, entity.StartsAt, entity.EndsAt, entity.Status, entity.Reason)).ToList();
        return Result<PagedResult<GetAllAppointmentsResult>>.Success(new PagedResult<GetAllAppointmentsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
