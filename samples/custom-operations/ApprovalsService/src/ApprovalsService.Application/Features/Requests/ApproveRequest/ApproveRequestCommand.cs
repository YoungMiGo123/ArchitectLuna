using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.ApproveRequest;

public sealed record ApproveRequestCommand(Guid Id, Guid ApprovedBy, string? Comment) : IRequest<Result<ApproveRequestResult>>;
