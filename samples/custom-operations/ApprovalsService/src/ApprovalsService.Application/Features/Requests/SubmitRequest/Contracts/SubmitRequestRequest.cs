namespace ApprovalsService.Application.Features.Requests.SubmitRequest.Contracts;

public sealed record SubmitRequestRequest(string Title, Guid RequestedBy, long AmountCents);
