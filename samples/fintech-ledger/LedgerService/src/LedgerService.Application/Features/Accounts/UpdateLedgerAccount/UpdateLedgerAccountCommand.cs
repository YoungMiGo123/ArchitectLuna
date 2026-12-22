namespace LedgerService.Application.Features.Accounts.UpdateLedgerAccount;

public sealed record UpdateLedgerAccountCommand(Guid Id, string AccountNumber, string Name, string Currency, string Type, bool IsClosed);
