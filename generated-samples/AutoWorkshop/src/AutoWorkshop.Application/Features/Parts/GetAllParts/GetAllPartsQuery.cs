using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Parts.GetAllParts;

public sealed record GetAllPartsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllPartsResult>>>;
