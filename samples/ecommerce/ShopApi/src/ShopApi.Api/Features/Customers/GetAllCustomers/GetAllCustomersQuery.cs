using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Customers.GetAllCustomers;

public sealed record GetAllCustomersQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllCustomersResult>>>;
