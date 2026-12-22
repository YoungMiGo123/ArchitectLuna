# Plan 015: Migrations project and the RentalService gaps

- **Status:** Done
- **Complexity:** L (solution layout, Core generation, model and spec schema, adapter × persistence matrix)
- **Author:** Claude Opus 5.6
- **Date started:** 2026-12-22
- **Checklist used:** [template-change](../workflow/checklists/template-change.md)

## Summary

Building a real rental service found 20 gaps. [Plan 014](014-close-engine-gaps.md) had already closed
3, 6, 8, 12, 17 and 19, and the query and `readOnly` halves of 2 and 9. This plan closes the rest.
The critical one is that adding a field left an existing table without its column, silently.

## Design decisions

1. **New solutions get a runnable `src/{Solution}.Migrations` project, and only it changes the
   schema.** The AppHost and Compose run it before the API; a pipeline runs it before a deploy. The
   API never changes tables. Chosen by the user over letting the API migrate at startup too.
2. **EF Core and Marten each use their own way.** EF Core: the project holds the EF migrations and
   applies them; no grate. Marten: the project applies Marten's own table changes, then runs plain
   SQL files with grate. Also the user's choice.
3. **Existing solutions keep the layout they have.** `apply` doesn't add the project or change who
   migrates; it warns when an entity change needs a schema change.
4. **Operations:** a command takes the same `returns` as a query. A command that stores nothing says
   so with a kind that answers 200 without `Location`.
5. **Fields:** `type: enum` with `values`, `default`, `unique: true`. A broken database constraint
   answers 409, and EF Core entity configurations get a protected region for hand-written ones.
6. **Overwritten edits:** the manifest records a hash per generated file. `plan` lists the files whose
   edits would be lost and `apply` backs them up first.

## Work split

| Part | Gaps |
|---|---|
| Migrations project | 1 |
| Operations | 2 (commands), 16, 18 |
| Fields and constraints | 7, 9 (`default`), 10, 14, 15 |
| Tool behaviour | 4, 5, 11, 13, 20 |

## Outcome

| Gap | Commit | New syntax |
|---|---|---|
| 1 Migrations project | `75a1f1f` | none |
| 2 Command results | `dd85fb8` | `returns:` and `collection:` on a command |
| 4 Entity named like its feature | `b5588b6` | none |
| 5 Overwritten edits | `47d5e6f` | none (`files.overwrittenEdits`) |
| 7 Constraints and 409 | `6f7b9f8` | none (a `configuration` region) |
| 9 Default values | `e9824d9` | `default: USD` |
| 10 `DateTimeOffset` | `2452297` | none |
| 11 Unknown types and rules | `5b4378c` | none (`warnings`) |
| 13 One version | `cd6e9c2` | none (`--version`) |
| 14 Enums | `60c11de` | `type: enum`, `values: [Free, Rented]` |
| 15 Unique fields | `8dbe6ef` | `unique: true` |
| 16 Rules on query parameters | `f8b4c9d` | `rules:` on a param |
| 18 Commands that store nothing | `97619e3` | `kind: action` |
| 20 Messages | `77dd918`, `46fa91a` | none |
| Files no longer needed, migration in the report | `0ea96ae` | none (`files.leftovers`, `migration`) |

3, 6, 8, 12, 17 and 19 were closed by plan 014.

Known limits:

- An EF Core exclusion constraint (overlapping bookings) is written by hand in the `configuration` region
  or a migration; the spec has no key for it.
- `ProblemDetailsExceptionHandler.cs` is written once, so an existing solution gets the 409 only after the
  edit in `docs/guide/troubleshooting.md`.
- Adding `default` to an existing field makes PUT reject a request without it.
- Marten drops columns added by hand to its own tables. Renaming a field drops its data.
- An entity named like a layer (`Domain`, `Application`) can still clash.
- SQL Server was built and its migration read, never run.
