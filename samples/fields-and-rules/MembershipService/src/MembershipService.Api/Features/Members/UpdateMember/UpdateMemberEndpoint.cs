using FluentValidation;
using Mediator;
using MembershipService.Common;
using MembershipService.Common.Results;
using MembershipService.Features.Members.UpdateMember;
using MembershipService.Features.Members.UpdateMember.Contracts;
using MembershipService.Responses;
using MembershipService.Results;


namespace MembershipService.Features.Members.UpdateMember;

public sealed class UpdateMemberEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/members/{id}", async (Guid id, UpdateMemberRequest request, IValidator<UpdateMemberCommand> validator, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<UpdateMemberResponse>>(StatusCodes.Status200OK)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
