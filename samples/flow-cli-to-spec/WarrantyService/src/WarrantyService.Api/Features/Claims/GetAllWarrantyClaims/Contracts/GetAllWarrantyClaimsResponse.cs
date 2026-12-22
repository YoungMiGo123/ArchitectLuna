namespace WarrantyService.Features.Claims.GetAllWarrantyClaims.Contracts;

public sealed record GetAllWarrantyClaimsResponse(Guid Id, string ProductSerial, DateOnly PurchasedOn, string CustomerEmail, string ReportedFault);
