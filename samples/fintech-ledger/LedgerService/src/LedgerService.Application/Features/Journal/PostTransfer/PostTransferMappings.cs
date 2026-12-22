
using LedgerService.Application.Features.Journal.PostTransfer.Contracts;


namespace LedgerService.Application.Features.Journal.PostTransfer;

public static class PostTransferMappings
{

    public static PostTransferCommand ToCommand(this PostTransferRequest request) =>
        new(request.FromAccountId, request.ToAccountId, request.AmountCents, request.Currency, request.Reference);



    public static PostTransferResponse ToResponse(this PostTransferResult result) =>
        new(result.Id);

}
