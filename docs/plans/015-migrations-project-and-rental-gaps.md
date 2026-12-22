# Plan 015: Migrations project and the RentalService gaps

- **Status:** In progress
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

Filled in when done.
