using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.GetAllTechnicians;

public sealed record GetAllTechniciansQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllTechniciansResult>>>;
