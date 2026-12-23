# luna-audit

An audit trail of entity changes. Mark an entity `luna-audit/audited` and every create, update and
delete of it (a soft delete too) writes an `AuditEntry`: who made it, when, the entity, its Id, the
action, and the fields that changed, old -> new, as JSON. The entry is saved by the same
`SaveChanges` as the change, so it commits or rolls back with it. `GET <entity route>/{id}/history`
reads an entity's trail back, newest first.

Use it when you must be able to answer "who changed this, when, and from what": customer records,
prices, permissions, anything regulated.

## Switch it on

```yaml
packs:
  - source: ./packs/luna-audit              # or a git/NuGet/zip source, see docs/packs.md
    options:                                # both optional
      table: AuditEntries                   # the audit table's name (default AuditEntries)
      retentionDays: 365                    # delete older entries (default 0: keep forever)
```

Needs EF Core: `persistence: efcore-postgres` or `efcore-sqlserver`. Any other persistence stops
`plan`/`apply` with a message saying so.

## Spec key

`luna-audit/audited` on an entity:

```yaml
features:
  - name: Members
    entities:
      - name: Member
        behaviours: [audit, correlation, softDelete]
        luna-audit/audited:
          exclude: [PasswordHash]           # never in the trail: not the value, not the name
        fields: [FullName: string, Email: string, PasswordHash: string]
      - name: Address
        luna-audit/audited: true            # every field, old and new values
        fields: [MemberId: Guid, Line1: string, City: string]
  - name: Plans
    entities:
      - name: Plan
        luna-audit/audited: { values: false }   # which fields changed, not their values
        fields: [Name: string, MonthlyCents: long]
```

`exclude` names must be fields of the entity (`plan`/`apply` say which one isn't). Leave the key
out (or write `false`) and the entity isn't audited.

## What it generates

Clean architecture paths (vertical slice: the Api project's `Persistence/` and `Common/` folders).

| File | What |
|---|---|
| `Infrastructure/Auditing/AuditEntry.cs` | the entity: Id, EntityType, EntityId, Action, Changes (JSON), UserId, CorrelationId, OccurredAt (UTC) |
| `Infrastructure/Auditing/AuditEntryConfiguration.cs` | the table (`jsonb` Changes on PostgreSQL), indexes on (EntityType, EntityId, OccurredAt) and OccurredAt; `apply` adds the migration |
| `Infrastructure/Auditing/AuditedEntities.cs` | which entities are audited and how (from the spec) |
| `Infrastructure/Auditing/AuditSaveChangesInterceptor.cs` | the EF Core `SaveChangesInterceptor` that writes the entries |
| `Infrastructure/Auditing/AuditTrail.cs` | reads an entity's history |
| `Infrastructure/Auditing/AuditRetentionService.cs` | only with `retentionDays` > 0: deletes old entries at startup and every 6 hours |
| `Infrastructure/Auditing/AuditRegistration.cs` | `services.ConfigureDbContext<TDbContext>(... AddInterceptors ...)`, the reader, the retention service |
| `Application/Common/Auditing/IAuditTrail.cs` | `IAuditTrail`, `AuditRecord`, `AuditChange`: inject it in a handler to read the trail |
| `Api/Common/Auditing/AuditHistoryEndpoints.cs` | minimal API: one `GET .../{id:guid}/history` per audited entity |
| `Api/Common/Auditing/AuditHistoryController.cs` | the same as a controller, with `apiStyle: controllers` |

All generated (rewritten on every apply). Fill: `registrations.services` (one call in
`PackRegistrations.cs`). No packages: EF Core and System.Text.Json are already there.

## What an entry holds

```json
{ "action": "Updated", "userId": "bob", "correlationId": "…", "occurredAt": "2026-12-23T15:42:33Z",
  "changes": [ { "field": "Email", "old": "ada@example.com", "new": "ada@lovelace.dev" },
               { "field": "Tier",  "old": "Basic",           "new": "Gold" } ] }
```

- **Created**: every recorded field with `new`. **Updated**: only the fields whose value changed,
  `old` and `new`. **Deleted**: every recorded field with `old` (the last values). A soft delete
  (`IsDeleted` turning true) is Deleted.
- Never recorded: excluded fields, the `Id` (it is `EntityId`), and the fields the behaviours stamp
  on every save (`CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `CorrelationId`, `IsDeleted`).
  An update that changes nothing else writes no entry.
- `values: false`: only `field`. Enums are stored by name.
- Who: `IUserContext.UserId` (the signed-in user's NameIdentifier claim; null when nobody is signed
  in), and the request's correlation id.

The history endpoint: `GET /api/v1/members/{id}/history?page=1&pageSize=20` (pageSize 1 to 100),
the same envelope and paging as `GetAll`. It answers for deleted rows too: the trail outlives them.

## Limits

- Only changes made through the app's DbContext are recorded: `ExecuteUpdate`/`ExecuteDelete`, raw
  SQL and other services writing to the database bypass the interceptor.
- The history endpoints have no authorization of their own, like the rest of the generated API
  today: add it with your own `endpoint.metadata`/`controller.attributes` pack or code before you
  expose them.
- Table name and retention are pack options, not a spec key: hooks and solution-wide templates can't
  read a solution-level spec key yet.
- Entries are written by the DbContext's interceptor, so the Migrations project (its own context,
  no DI) writes none.

## How it was proven

`packs/samples/luna-audit/prove.sh` applies `membership.yaml`, builds, runs the tests, starts
PostgreSQL, runs the migrations and the Api (with a sample-only sign-in from an `X-Demo-User`
header), and checks with curl and psql: create, update and soft delete of a Member write Created,
Updated (Email and Tier, old -> new) and Deleted entries with the right user and correlation id; a
change of only `PasswordHash` writes nothing and the hash is nowhere in the table; a create the
database refuses (duplicate email, 409) leaves no entry; the history endpoint reads 3 entries newest
first, pages, and refuses `pageSize=0`; a nested entity's history route; Plan stores field names
only; Visit (not audited) writes nothing; retention deletes a 400-day-old entry at startup and keeps
a 10-day-old one. It then applies and builds with Wolverine, vertical slice, controllers and SQL
Server, shows `apply` adding a migration when the pack joins an existing solution, refuses
`in-memory`, and checks `validate` on `bad-misspelt-key.yaml` and `bad-value.yaml`.
