namespace LedgerService.Application.Features.Journal.GetAllPostings;

public sealed record GetAllPostingsQuery(int Page = 1, int PageSize = 20);
