using Lending.Application.Common.Chains;
using Lending.Application.Common.Results;
using Lending.Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lending.Application.Features.Loans.ApproveLoan.Links;

/// <summary>Nobody approves their own loan.</summary>
public sealed class CheckFraudScore(ILendingDbContextFactory dbContextFactory) : IChainLink<ApproveLoanCommand>
{
    public async ValueTask<Error?> HandleAsync(ApproveLoanCommand request, ChainNext next, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var customer = await dbContext.Loans.Where(l => l.Id == request.Id).Select(l => l.CustomerId).FirstOrDefaultAsync(cancellationToken);
        return customer == request.ApproverId ? Error.Forbidden("A customer can't approve their own loan.") : await next();
    }
}
