namespace WarrantyService.Features.Claims.GetWarrantyClaimById;

public sealed record GetWarrantyClaimByIdResult(Guid Id, string ProductSerial, DateOnly PurchasedOn, string CustomerEmail, string ReportedFault);
