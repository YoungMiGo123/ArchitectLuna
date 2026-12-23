using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.GetAllMechanics;

public sealed record GetAllMechanicsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllMechanicsResult>>>;
