using Lending.Application.Common.Chains;
using Lending.Application.Common.Results;
using Lending.Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lending.Application.Features.Loans.ApproveLoan.Links;

/// <summary>No single loan above 50,000.00 is approved.</summary>
public sealed class CheckCreditLimit(ILendingDbContextFactory dbContextFactory) : IChainLink<ApproveLoanCommand>
{
    public const long LimitCents = 5_000_000;

    public async ValueTask<Error?> HandleAsync(ApproveLoanCommand request, ChainNext next, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var amount = await dbContext.Loans.Where(l => l.Id == request.Id).Select(l => (long?)l.AmountCents).FirstOrDefaultAsync(cancellationToken);
        if (amount is null)
        {
            return Error.NotFound($"Loan '{request.Id}' was not found.");
        }

        return amount > LimitCents ? Error.Conflict($"The loan is over the credit limit of {LimitCents / 100m:N2}.") : await next();
    }
}
