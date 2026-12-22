# Support desk (domain sample): Mediator, Marten, vertical slice

Tickets with comments, and agents. Mediator with Marten in one project, minimal APIs, schema created at startup. Note `ListOpenTickets`: its only param ends in `Id`, so it goes in the URL, which makes it required even though its type is `Guid?`. Give such a query a second param or an explicit `route` if the value should be optional.

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `marten` |
| `architecture` | `vertical-slice` |
| `apiStyle` | `minimal-api` |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `on-startup` |

Spec: [`solution.yaml`](solution.yaml). Generated solution: [`SupportDesk/`](../../generated-samples/SupportDesk/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply solution.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd generated-samples/SupportDesk
dotnet build
docker compose up --build        # PostgreSQL plus the API on http://localhost:26859/swagger
```

Without Docker, start PostgreSQL yourself, set `ConnectionStrings__Default` to point at it, and run
`dotnet run --project src/SupportDesk.Migrations` (creates the tables), then `dotnet run --project src/SupportDesk.Api`. Marten doesn't create the database itself, so create it first (`createdb supportdesk`); Docker does that for you.

With the database running, `dotnet test` runs the generated tests.

Run against PostgreSQL 16: create and paged list work.

## What to look at

- `SupportDesk/src/SupportDesk.Api/Features/Tickets/CreateTicket/CreateTicketHandler.cs`: a Mediator handler that opens a short-lived Marten session from a factory; `Ticket` is soft-deleted
- `SupportDesk/src/SupportDesk.Api/Persistence/`: documents and Marten registration

## Routes

```
GET    /api/v1/agents
POST   /api/v1/agents
DELETE /api/v1/agents/{id}
GET    /api/v1/agents/{id}
PUT    /api/v1/agents/{id}
GET    /api/v1/tickets
POST   /api/v1/tickets
GET    /api/v1/tickets/list-open-tickets/{assignedAgentId}
GET    /api/v1/tickets/ticket-comments
POST   /api/v1/tickets/ticket-comments
DELETE /api/v1/tickets/ticket-comments/{id}
GET    /api/v1/tickets/ticket-comments/{id}
PUT    /api/v1/tickets/ticket-comments/{id}
DELETE /api/v1/tickets/{id}
GET    /api/v1/tickets/{id}
PUT    /api/v1/tickets/{id}
PUT    /api/v1/tickets/{id}/assign-ticket
PUT    /api/v1/tickets/{id}/resolve-ticket
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/support-desk/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
