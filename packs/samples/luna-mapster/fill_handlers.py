"""Writes the bookshop sample's three bespoke handler bodies (the code a team would write).

Usage: python3 -I fill_handlers.py <solution folder>

The bodies are the same with and without the luna-mapster pack: they call DiscontinueBookResult.From(entity)
and SearchBooksResult.Projection, which the pack routes through Mapster and the stock templates write by hand.
Mediator only (the sample's adapter).
"""
import pathlib
import re
import sys

BODIES = {
    "DiscontinueBook": """
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var book = await dbContext.Books.FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (book is null)
        {
            return Result<DiscontinueBookResult>.Failure(Error.NotFound($"Book '{message.Id}' was not found."));
        }

        book.InPrint = false;
        book.DiscontinuedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DiscontinueBookResult>.Success(DiscontinueBookResult.From(book));
""",
    "QuoteOrder": """
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var book = await dbContext.Books.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.BookId, cancellationToken);
        if (book is null)
        {
            return Result<QuoteOrderResult>.Failure(Error.NotFound($"Book '{message.BookId}' was not found."));
        }

        return Result<QuoteOrderResult>.Success(new QuoteOrderResult(book.Id, message.Quantity, book.PriceCents, book.PriceCents * message.Quantity));
""",
    "SearchBooks": """
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var query = dbContext.Books.AsNoTracking();
        if (message.Format is { } format)
        {
            query = query.Where(x => x.Format == format);
        }

        if (message.MaxPriceCents is { } maxPriceCents)
        {
            query = query.Where(x => x.PriceCents <= maxPriceCents);
        }

        // The projection runs in the database: only the result's columns are read.
        var books = await query.OrderBy(x => x.Title).Select(SearchBooksResult.Projection).ToListAsync(cancellationToken);
        return Result<IReadOnlyList<SearchBooksResult>>.Success(books);
""",
}

REGION = re.compile(
    r'(// <architect:region name="handler-body">\n)(.*?)(\n[ \t]*// </architect:region>)', re.DOTALL)


def main(root: str) -> None:
    for name, body in BODIES.items():
        matches = list(pathlib.Path(root).glob(f"src/**/{name}Handler.cs"))
        if len(matches) != 1:
            sys.exit(f"expected one {name}Handler.cs under {root}, found {len(matches)}")
        path = matches[0]
        text = path.read_text()
        new, count = REGION.subn(lambda m: m.group(1) + body.strip("\n") + m.group(3), text)
        if count != 1:
            sys.exit(f"no handler-body region in {path}")
        path.write_text(new)
        print(f"  wrote the {name} handler body")


if __name__ == "__main__":
    main(sys.argv[1])
