# Samples

Specs for `architect-luna apply`. Each builds a whole solution. Only specs live here; an example of
the generated output is in [`generated-samples/`](../generated-samples/).

Every sample follows the same convention: `solution.yaml` holds the settings and
`include: [modules]`; each feature is one file under `modules/<module>/`; every feature belongs to a
module; every solution is `.slnx`. Together they cover both adapters, every persistence provider,
both architectures and both API styles.

| Sample | Modules | Adapter | Persistence | Layout | API style |
|---|---|---|---|---|---|
| `commerce` | Catalog, Customers, Ordering, Billing, Shipping (11 features) | Wolverine (DB outbox + transactions) | EF Core PostgreSQL | Clean Architecture | controllers |
| `clinic` | Patients, Scheduling, Pharmacy, Billing (7 features) | Mediator | in-memory | vertical slice | Minimal API |
| `logistics` | Fleet, Dispatch, Warehousing | Wolverine (Marten integration) | Marten | Clean Architecture | Minimal API |
| `hr` | People, Leave, Payroll | Mediator | EF Core SQL Server | Clean Architecture | controllers |
| `events` | Venues, Shows, Ticketing | Mediator | EF Core PostgreSQL | vertical slice | controllers |
| `helpdesk` | Support, Knowledge | Wolverine | in-memory | vertical slice | Minimal API |
| `billing` | Billing, Customers | Mediator | in-memory | Clean Architecture | Minimal API |
| `catalog` | Catalog | Wolverine (DB outbox + transactions) | EF Core PostgreSQL | vertical slice | controllers |

```bash
architect-luna apply samples/commerce/solution.yaml --output ~/src
```

How the multi-file layout works:

- `solution.yaml` holds the scaffold settings and an `include:` list. An entry is a file or a
  folder; a folder means every `*.yaml`/`*.yml` beneath it, sorted by path.
- Every included file is **one feature**: `module:`, `name:`, `entities:`,
  `commands:`, `queries:` — the same keys as an entry under `features:`.
- A module's code is generated under `Modules/{Module}/` in every project, its routes under
  `/api/{module}/{feature}`, and (EF Core / Marten) its tables in a `{module}` database schema.
- With `apiStyle: controllers` there is one controller per route group (`InvoicesController`
  holds exactly the `/api/billing/invoices` endpoints), next to its feature's slices in
  `Features/{Feature}/`.

Run one: `architect-luna apply samples/clinic/solution.yaml --output ~/src`, then
`dotnet run --project ~/src/Clinic/src/Clinic.Api` (in-memory, nothing else needed). For a database
sample, `docker compose up -d db` in the generated folder first.
