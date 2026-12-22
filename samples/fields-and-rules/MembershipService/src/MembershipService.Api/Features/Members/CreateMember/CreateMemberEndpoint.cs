using FluentValidation;
using Mediator;
using MembershipService.Common;
using MembershipService.Common.Results;
using MembershipService.Features.Members.CreateMember;
using MembershipService.Features.Members.CreateMember.Contracts;
using MembershipService.Responses;
using MembershipService.Results;


namespace MembershipService.Features.Members.CreateMember;

public sealed class CreateMemberEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/members", async (CreateMemberRequest request, IValidator<CreateMemberCommand> validator, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/members/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateMemberResponse>>(StatusCodes.Status201Created)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
