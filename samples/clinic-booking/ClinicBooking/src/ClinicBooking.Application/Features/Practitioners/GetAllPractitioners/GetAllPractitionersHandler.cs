using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Practitioners.GetAllPractitioners;

public sealed class GetAllPractitionersHandler : IRequestHandler<GetAllPractitionersQuery, Result<PagedResult<GetAllPractitionersResult>>>
{

    private readonly IClinicBookingDbContext dbContext;

    public GetAllPractitionersHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<PagedResult<GetAllPractitionersResult>>> Handle(GetAllPractitionersQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Practitioners.LongCountAsync(cancellationToken);
        var entities = await dbContext.Practitioners.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllPractitionersResult(entity.Id, entity.FullName, entity.Specialty, entity.ConsultationMinutes, entity.AcceptingNewPatients)).ToList();
        return Result<PagedResult<GetAllPractitionersResult>>.Success(new PagedResult<GetAllPractitionersResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
