# luna-chain: chain of responsibility

A chain of responsibility passes a request along an ordered list of handlers ("links"). Each link
either **stops** the request with an error, or **passes it on** to the next one, and may do work
before and after the links behind it. luna-chain declares an operation's links in the spec and runs
them, in that order, before the operation's handler body: credit checks before a loan is approved,
stock and fraud checks before an order is placed, house rules before a quote.

Use it when an operation has several independent rules that each may refuse it, that a team adds,
removes and reorders over time. For one rule, write it in the handler or the validator.

It works with both adapters (`mediator`, `wolverine`), both architectures, both API styles and every
persistence option.

## Switch it on

```yaml
packs:
  - source: ../packs/luna-chain        # a folder; or a zip, git, NuGet, S3 or Azure Blob source (docs/packs.md)
```

## Spec key

| Key | On | Value |
|---|---|---|
| `luna-chain/chain` | a command or a query | the links, in the order they run: C# class names, each once |

```yaml
features:
  - name: Loans
    commands:
      - name: ApproveLoan
        kind: update
        returns: Loan
        fields: [ApproverId: Guid, SecondApproverId: Guid?]
        luna-chain/chain: [CheckCreditLimit, CheckFraudScore, RequireSecondApprover]
    queries:
      - name: QuoteLoan
        params: [AmountCents: long, Months: int]
        returns: [MonthlyCents: long]
        luna-chain/chain: [CapLoanTerm]
```

`validate` checks the key: a link that isn't a class name, a link listed twice, an empty chain, the
key on a feature or entity, or a misspelt key (`luna-chain/chian`, with a "did you mean") are errors
with the spec's line.

## What it generates

| File | Ownership | What |
|---|---|---|
| `<Application>/Common/Chains/Chain.cs` | generated | `IChainLink<TRequest>`, `ChainNext` and `Chain<TRequest>`, which runs the links in order, each in its own trace span (`Luna.Chains`) |
| `<feature>/<Operation>/<Operation>Chain.cs` | generated | the operation's chain: its links in the spec's order. Reorder the spec, apply, and the chain follows |
| `<feature>/<Operation>/Links/<Link>.cs` | once | one class per link, yours to write: `HandleAsync(request, next, ct)` returns `next()` to pass the request on, or an `Error` to stop it. Inject what it needs through its constructor |
| the operation's handler | generated | gets the chain (`handler.services`) and runs it before its `handler-body` region; a stop answers with the link's error (`Error.Validation` → 400, `Forbidden` → 403, `Conflict` → 409, ...) |
| `<Api>/PackRegistrations.cs` | generated | registers every chain and link (scoped) |

A link file is written once and never regenerated, so your code is safe. Removing a link from the
spec removes it from the chain; delete its file when you no longer need it. Removing the key removes
the chain's generated files through the usual removal guard.

```csharp
public sealed class CheckCreditLimit(ILendingDbContextFactory dbContextFactory) : IChainLink<ApproveLoanCommand>
{
    public async ValueTask<Error?> HandleAsync(ApproveLoanCommand request, ChainNext next, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var amount = await dbContext.Loans.Where(l => l.Id == request.Id).Select(l => l.AmountCents).FirstAsync(cancellationToken);
        return amount > 5_000_000 ? Error.Conflict("The loan is over the credit limit.") : await next();
    }
}
```

## Options and packages

None: it uses only what the generated solution has.

## Limits

- One chain per operation, on bespoke commands and queries (CRUD operations take no spec keys).
- In a bespoke handler the chain is injected into the handler's `services` region: an untouched
  region gets it on the next apply; if you edited that region, apply keeps yours and names it as
  stale, and you add the chain parameter yourself.

## How it was proven

`packs/samples/luna-chain/prove.sh` (lending service, Postgres in Docker): applies the spec, writes
the four links and the two handler bodies, builds with warnings as errors, runs the tests, then over
HTTP: a request every link lets through is approved (200); each link stops what it should (409 over
the limit, 403 self-approval, 400 without a second approver); a request two links would stop gets the
first link's answer; after reordering the links in the spec and applying again, the link files are
kept, the chain is regenerated and the same request gets the other link's answer; the query's chain
refuses a 72-month quote and answers a 12-month one. It also applies and builds the Wolverine and the
vertical-slice + controllers shapes, and shows `validate`'s errors for `bad-key.yaml` and
`bad-value.yaml`.
