using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.SubmitRequest;

public sealed record SubmitRequestCommand(string Title, Guid RequestedBy, long AmountCents) : IRequest<Result<SubmitRequestResult>>;
