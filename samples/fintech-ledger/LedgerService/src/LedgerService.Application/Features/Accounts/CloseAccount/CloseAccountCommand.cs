namespace LedgerService.Application.Features.Accounts.CloseAccount;

public sealed record CloseAccountCommand(Guid Id, Guid ClosedBy);
