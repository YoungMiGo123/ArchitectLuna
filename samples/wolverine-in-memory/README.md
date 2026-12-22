# Wolverine with in-memory storage, Clean Architecture

Wolverine handlers (static `Handle` methods that receive the store as a parameter) in Clean Architecture with in-memory storage. Two entities in one feature (`Note` nests under `/api/notebooks/notes`) and an optional field (`Body: string?`).

| Option | Value |
|---|---|
| `adapter` | `wolverine` |
| `persistence` | `in-memory` |
| `architecture` | `clean-architecture` |
| `apiStyle` | `minimal-api` |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `manual` (default) |

Spec: [`wolverine-in-memory.yaml`](wolverine-in-memory.yaml). Generated solution: [`NotesService/`](NotesService/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply wolverine-in-memory.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd samples/wolverine-in-memory/NotesService
dotnet build
dotnet test
dotnet run --project src/NotesService.Api    # http://localhost:5080/swagger
```

## What to look at

- `NotesService/src/NotesService.Application/Features/Notebooks/CreateNote/CreateNoteHandler.cs`: compare with the Mediator handler in the billing sample
- `NotesService/src/NotesService.Api/Program.cs`: Wolverine is registered with `UseWolverine`, and `UseFluentValidation` runs the validators before every handler

## Routes

```
GET    /api/notebooks
POST   /api/notebooks
GET    /api/notebooks/notes
POST   /api/notebooks/notes
DELETE /api/notebooks/notes/{id}
GET    /api/notebooks/notes/{id}
PUT    /api/notebooks/notes/{id}
DELETE /api/notebooks/{id}
GET    /api/notebooks/{id}
PUT    /api/notebooks/{id}
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/wolverine-in-memory/wolverine-in-memory.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
