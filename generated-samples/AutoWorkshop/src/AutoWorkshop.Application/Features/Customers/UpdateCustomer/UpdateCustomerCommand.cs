using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Customers.UpdateCustomer;

public sealed record UpdateCustomerCommand(Guid Id, string FullName, string Email, string MobileNumber, global::AutoWorkshop.Domain.Enums.CustomerPreferredContact PreferredContact) : IRequest<Result<UpdateCustomerResult>>;
