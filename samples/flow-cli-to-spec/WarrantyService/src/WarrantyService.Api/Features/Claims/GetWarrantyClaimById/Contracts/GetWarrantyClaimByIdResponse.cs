namespace WarrantyService.Features.Claims.GetWarrantyClaimById.Contracts;

public sealed record GetWarrantyClaimByIdResponse(Guid Id, string ProductSerial, DateOnly PurchasedOn, string CustomerEmail, string ReportedFault);
