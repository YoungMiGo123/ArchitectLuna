using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.WithdrawRequest;

public sealed record WithdrawRequestCommand(Guid Id) : IRequest<Result<WithdrawRequestResult>>;
