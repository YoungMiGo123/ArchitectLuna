namespace WarrantyService.Features.Claims.CreateWarrantyClaim;

public sealed record CreateWarrantyClaimCommand(string ProductSerial, DateOnly PurchasedOn, string CustomerEmail, string ReportedFault);
