# Wolverine with in-memory storage, Clean Architecture

Wolverine handlers (static `Handle` methods that receive the store as a parameter) in Clean Architecture with in-memory storage. Two entities in one feature (`Note` nests under `/api/v1/notebooks/notes`) and an optional field (`Body: string?`).

| Option | Value |
|---|---|
| `adapter` | `wolverine` |
| `persistence` | `in-memory` |
| `architecture` | `clean-architecture` |
| `apiStyle` | `minimal-api` |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `manual` (default) |

Spec: [`solution.yaml`](solution.yaml). Generated solution: [`NotesService/`](../../generated-samples/NotesService/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply solution.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd generated-samples/NotesService
dotnet build
dotnet test
dotnet run --project src/NotesService.Api    # http://localhost:23281/swagger
```

## What to look at

- `NotesService/src/NotesService.Application/Features/Notebooks/CreateNote/CreateNoteHandler.cs`: compare with the Mediator handler in the billing sample
- `NotesService/src/NotesService.Api/Program.cs`: Wolverine is registered with `UseWolverine`, and `UseFluentValidation` runs the validators before every handler

## Routes

```
GET    /api/v1/notebooks
POST   /api/v1/notebooks
GET    /api/v1/notebooks/notes
POST   /api/v1/notebooks/notes
DELETE /api/v1/notebooks/notes/{id}
GET    /api/v1/notebooks/notes/{id}
PUT    /api/v1/notebooks/notes/{id}
DELETE /api/v1/notebooks/{id}
GET    /api/v1/notebooks/{id}
PUT    /api/v1/notebooks/{id}
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/wolverine-in-memory/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
