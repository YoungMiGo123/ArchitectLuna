using ClinicBooking.Application.Common.Results;
using Mediator;


namespace ClinicBooking.Application.Features.Patients.FindPatientByEmail;

public sealed class FindPatientByEmailHandler : IRequestHandler<FindPatientByEmailQuery, Result<FindPatientByEmailResult>>
{

    public async ValueTask<Result<FindPatientByEmailResult>> Handle(FindPatientByEmailQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
