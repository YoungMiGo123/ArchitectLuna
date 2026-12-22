# Spec patterns: from a description to a spec

Worked examples for the `architect-luna` skill. Every example here validates with
`architect-luna validate` (a test in the repo checks that).

The examples are inline so each fits in one block. When you write a real spec, put each entry under `features:`
in a file of its own (`features/<feature>.yaml`) and list `include: [features]` in `solution.yaml` instead.

## "A billing API with invoices, line items and customers, on Postgres"

```yaml
# yaml-language-server: $schema=./architect-luna.spec.schema.json
solution: BillingService
persistence: efcore-postgres
features:
  - name: Invoices
    entities:
      - name: Invoice
        fields:
          - CustomerId: Guid
          - name: AmountCents
            type: long
            rules: [GreaterThan(0)]
          - name: Currency
            type: string
            rules: [MaximumLength(3)]
          - DueDate: DateOnly
      - name: LineItem
        fields:
          - { name: InvoiceId, type: Guid, references: Invoice }
          - Description: string
          - name: Quantity
            type: int
            rules: [GreaterThan(0)]
  - name: Customers
    entities:
      - name: Customer
        fields:
          - Name: string
          - Email: string
          - Phone: string?
```

Notes: "line items" belong to invoices, so they are a second entity in the same feature (routes
`/api/v1/invoices/line-items`). A link to another entity is a `Guid` field named `<Entity>Id` with
`references`, so that an unknown id answers 400.

## "...and let me void an invoice with a reason, and search invoices by customer"

Add bespoke operations to the feature:

```yaml
    commands:
      - name: VoidInvoice
        kind: update          # PUT /api/v1/invoices/{id}/void-invoice, gets an Id
        fields:
          - Reason: string
        returns: Invoice      # optional: an entity or a list of fields; the Id when left out
    queries:
      - name: SearchInvoices
        params:
          - CustomerId: Guid  # GET /api/v1/invoices/search-invoices/{customerId}
        returns: Invoice      # an entity, or a list of fields
        paged: true           # or collection: true
```

`params` take `rules` like fields, for example
`{ name: EndDate, type: DateOnly, rules: [GreaterThan(x => x.StartDate)] }`.

For something that stores nothing (a price quote, a check), use `kind: action` with `returns`: a POST that
answers 200 without a `Location`.

If voiding sets a field, give the entity `{ name: VoidedAt, type: "DateTime?", readOnly: true }`: a normal
PUT then can't clear it. Give a `route` (e.g. `route: /api/invoices/{id}/void`) when the person names one.

## "A small task tracker, one project, no database"

```yaml
solution: TaskTracker
architecture: vertical-slice
persistence: in-memory
features:
  - name: Tasks
    entities:
      - name: TaskItem          # avoid names that clash with .NET types (Task, Thread, Type)
        fields:
          - Title: string
          - name: Priority
            type: int
            rules: ["InclusiveBetween(1, 5)"]   # quote rules that contain a comma
          - Done: bool
          - DueAt: DateTime?
```

## "Use Wolverine and controllers, SQL Server"

```yaml
solution: OrdersApi
adapter: wolverine
persistence: efcore-sqlserver
apiStyle: controllers
database:
  applyMode: on-generate  # apply also runs the Migrations project
features:
  - name: Orders
    entities:
      - name: Order
        fields:
          - CustomerId: Guid
          - TotalCents: long
```

## Changing an existing solution

| Request | Spec change | Apply needs |
|---|---|---|
| "Add a phone number to customers" | add `- Phone: string?` to `Customer.fields` | nothing special |
| "Amounts must be positive" | add `rules: [GreaterThan(0)]` to the field (long form) | nothing special |
| "Add a Payments entity" | add an entity to a feature | nothing special |
| "Drop the LineItem entity" | remove it | `--allow-removals`, after the person's yes |
| "Rename Customer to Client" | remove + add | `--allow-removals`, after the person's yes; hand-written code is in `.architect/removed/` |
| "Switch to Postgres" | not possible in place (`fixed-setting-changed`) | a new solution |
