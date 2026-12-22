using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Customers.GetAllCustomers;

public sealed record GetAllCustomersQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllCustomersResult>>>;
