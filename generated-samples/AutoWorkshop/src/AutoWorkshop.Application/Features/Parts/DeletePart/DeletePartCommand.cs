using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Parts.DeletePart;

public sealed record DeletePartCommand(Guid Id) : IRequest<Result<DeletePartResult>>;
