namespace WarrantyService.Features.Claims.CreateWarrantyClaim.Contracts;

public sealed record CreateWarrantyClaimRequest(string ProductSerial, DateOnly PurchasedOn, string CustomerEmail, string ReportedFault);
