namespace WarrantyService.Features.Claims.UpdateWarrantyClaim.Contracts;

public sealed record UpdateWarrantyClaimRequest(string ProductSerial, DateOnly PurchasedOn, string CustomerEmail, string ReportedFault);
