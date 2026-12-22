using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Patients.GetAllPatients;

public sealed class GetAllPatientsHandler : IRequestHandler<GetAllPatientsQuery, Result<PagedResult<GetAllPatientsResult>>>
{

    private readonly IClinicBookingDbContext dbContext;

    public GetAllPatientsHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<PagedResult<GetAllPatientsResult>>> Handle(GetAllPatientsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Patients.LongCountAsync(cancellationToken);
        var entities = await dbContext.Patients.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllPatientsResult(entity.Id, entity.FirstName, entity.LastName, entity.DateOfBirth, entity.Email, entity.PhoneNumber, entity.MedicalAidNumber)).ToList();
        return Result<PagedResult<GetAllPatientsResult>>.Success(new PagedResult<GetAllPatientsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
