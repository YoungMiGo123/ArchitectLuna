# Custom operations: commands and queries beyond CRUD

Bespoke commands of each `kind` (`create` → POST, `update` → PUT with `{id}`, `delete` → DELETE with `{id}`), queries with and without params, two explicit `route`s, and a feature (`Reports`) with no entity at all.

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `in-memory` |
| `architecture` | `clean-architecture` |
| `apiStyle` | `minimal-api` (default) |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `manual` (default) |

Spec: [`custom-operations.yaml`](custom-operations.yaml). Generated solution: [`ApprovalsService/`](ApprovalsService/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply custom-operations.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd samples/custom-operations/ApprovalsService
dotnet build
dotnet test
dotnet run --project src/ApprovalsService.Api    # http://localhost:5080/swagger
```

## What to look at

- `ApprovalsService/src/ApprovalsService.Api/Features/Requests/RejectRequest/RejectRequestEndpoint.cs`: a command with an explicit route
- `ApprovalsService/src/ApprovalsService.Application/Features/Reports/`: a feature without an entity: only placeholders
- `ApprovalsService/src/ApprovalsService.Application/Features/Requests/ListPendingRequests/ListPendingRequestsResult.cs`: a bespoke query's result repeats its params (see [known limits](../../docs/guide/known-limits.md))

## Routes

```
POST   /api/reports
GET    /api/reports/get-approval-statistics
GET    /api/requests
POST   /api/requests
GET    /api/requests/list-pending-requests
POST   /api/requests/submit-request
DELETE /api/requests/{id}
GET    /api/requests/{id}
PUT    /api/requests/{id}
PUT    /api/requests/{id}/approve-request
GET    /api/requests/{id}/history
PUT    /api/requests/{id}/reject
DELETE /api/requests/{id}/withdraw-request
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/custom-operations/custom-operations.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
