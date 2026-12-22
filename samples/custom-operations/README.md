# Custom operations: commands and queries beyond CRUD

Bespoke commands of each `kind` (`create` → POST, `update` → PUT with `{id}`, `delete` → DELETE with `{id}`, `action` → POST that stores nothing), queries with and without params, two explicit `route`s, and a feature (`Reports`) with no entity at all.

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `efcore-postgres` |
| `architecture` | `clean-architecture` |
| `apiStyle` | `minimal-api` (default) |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `on-startup` |

Spec: [`solution.yaml`](solution.yaml). Generated solution: [`ApprovalsService/`](../../generated-samples/ApprovalsService/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply solution.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd generated-samples/ApprovalsService
dotnet build
dotnet test
dotnet run --project src/ApprovalsService.AppHost    # PostgreSQL (needs Docker) and the API on http://localhost:23273/swagger
```

## What to look at

- `ApprovalsService/src/ApprovalsService.Api/Features/Requests/RejectRequest/RejectRequestEndpoint.cs`: a command with an explicit route
- `ApprovalsService/src/ApprovalsService.Application/Features/Requests/ApproveRequest/ApproveRequestResult.cs`: a command that `returns` an entity
- `ApprovalsService/src/ApprovalsService.Api/Features/Requests/PreviewApproval/PreviewApprovalEndpoint.cs`: an `action`, which answers 200 without a `Location`
- `ApprovalsService/src/ApprovalsService.Application/Features/Reports/`: a feature without an entity: only placeholders
- `ApprovalsService/src/ApprovalsService.Application/Features/Reports/GetApprovalStatistics/GetApprovalStatisticsValidator.cs`: `rules` on a query parameter, checked against another one
- `ApprovalsService/src/ApprovalsService.Application/Features/Requests/ListPendingRequests/ListPendingRequestsResult.cs`: a bespoke query without `returns` repeats its params (see [queries](../../docs/guide/spec-reference.md#queries))

## Routes

```
POST   /api/v1/reports
GET    /api/v1/reports/get-approval-statistics
GET    /api/v1/requests
POST   /api/v1/requests
GET    /api/v1/requests/list-pending-requests
POST   /api/v1/requests/preview-approval
POST   /api/v1/requests/submit-request
DELETE /api/v1/requests/{id}
GET    /api/v1/requests/{id}
PUT    /api/v1/requests/{id}
PUT    /api/v1/requests/{id}/approve-request
GET    /api/v1/requests/{id}/history
PUT    /api/v1/requests/{id}/reject
DELETE /api/v1/requests/{id}/withdraw-request
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/custom-operations/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
