# Fields and rules: every common type, optional fields, validation

All three ways to write a field (`Name: Type`, `"Name:Type"`, and the long form with rules). One entity with every common field type (`string`, `Guid`, `int`, `long`, `decimal`, `bool`, `DateOnly`, `TimeOnly`, `DateTime`, `DateTimeOffset`, an enum), optional fields (`?`), the rules added automatically, rules with commas and quotes, a regular expression with a custom message, and a `Must(...)` lambda. Read the spec's comments next to the generated validator.

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `efcore-postgres` |
| `architecture` | `vertical-slice` |
| `apiStyle` | `minimal-api` (default) |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `on-startup` |

Spec: [`solution.yaml`](solution.yaml). Generated solution: [`MembershipService/`](../../generated-samples/MembershipService/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply solution.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd generated-samples/MembershipService
dotnet build
dotnet test
dotnet run --project src/MembershipService.AppHost    # PostgreSQL (needs Docker) and the API on http://localhost:23150/swagger
```

## What to look at

- `MembershipService/src/MembershipService.Api/Features/Members/CreateMember/CreateMemberValidator.cs`: every rule as FluentValidation code; the automatic `NotEmpty()` and `EmailAddress()` come first
- `MembershipService/src/MembershipService.Api/Features/Members/CreateMember/CreateMemberCommand.cs`: the C# types, optional ones with `?`

## Routes

```
GET    /api/v1/members
POST   /api/v1/members
DELETE /api/v1/members/{id}
GET    /api/v1/members/{id}
GET    /api/v1/members/members-in-tier
PUT    /api/v1/members/{id}
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/fields-and-rules/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
