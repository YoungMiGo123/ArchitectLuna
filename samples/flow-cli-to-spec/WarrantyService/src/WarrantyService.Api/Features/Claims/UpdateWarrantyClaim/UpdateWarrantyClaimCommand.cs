namespace WarrantyService.Features.Claims.UpdateWarrantyClaim;

public sealed record UpdateWarrantyClaimCommand(Guid Id, string ProductSerial, DateOnly PurchasedOn, string CustomerEmail, string ReportedFault);
