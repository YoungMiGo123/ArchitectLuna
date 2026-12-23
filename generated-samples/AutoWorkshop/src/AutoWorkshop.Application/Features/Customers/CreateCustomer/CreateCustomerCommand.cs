using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Customers.CreateCustomer;

public sealed record CreateCustomerCommand(string FullName, string Email, string MobileNumber, global::AutoWorkshop.Domain.Enums.CustomerPreferredContact PreferredContact) : IRequest<Result<CreateCustomerResult>>;
