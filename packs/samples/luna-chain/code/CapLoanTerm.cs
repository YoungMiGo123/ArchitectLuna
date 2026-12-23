using Lending.Application.Common.Chains;
using Lending.Application.Common.Results;

namespace Lending.Application.Features.Loans.QuoteLoan.Links;

/// <summary>Terms run from 1 to 60 months.</summary>
public sealed class CapLoanTerm : IChainLink<QuoteLoanQuery>
{
    public ValueTask<Error?> HandleAsync(QuoteLoanQuery request, ChainNext next, CancellationToken cancellationToken) =>
        request.Months is < 1 or > 60 ? ValueTask.FromResult<Error?>(Error.Validation("A loan runs for 1 to 60 months.")) : next();
}
