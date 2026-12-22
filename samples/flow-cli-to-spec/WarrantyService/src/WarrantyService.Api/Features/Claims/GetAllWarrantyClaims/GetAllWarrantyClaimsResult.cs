namespace WarrantyService.Features.Claims.GetAllWarrantyClaims;

public sealed record GetAllWarrantyClaimsResult(Guid Id, string ProductSerial, DateOnly PurchasedOn, string CustomerEmail, string ReportedFault);
