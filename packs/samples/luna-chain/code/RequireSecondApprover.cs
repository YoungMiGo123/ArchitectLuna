using Lending.Application.Common.Chains;
using Lending.Application.Common.Results;
using Lending.Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lending.Application.Features.Loans.ApproveLoan.Links;

/// <summary>Loans above 10,000.00 need a second approver, who isn't the first.</summary>
public sealed class RequireSecondApprover(ILendingDbContextFactory dbContextFactory) : IChainLink<ApproveLoanCommand>
{
    public async ValueTask<Error?> HandleAsync(ApproveLoanCommand request, ChainNext next, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var amount = await dbContext.Loans.Where(l => l.Id == request.Id).Select(l => l.AmountCents).FirstOrDefaultAsync(cancellationToken);
        if (amount > 1_000_000 && (request.SecondApproverId is null || request.SecondApproverId == request.ApproverId))
        {
            return Error.Validation("Loans above 10,000.00 need a second approver.");
        }

        return await next();
    }
}
