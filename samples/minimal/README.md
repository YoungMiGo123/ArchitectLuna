# Minimal: the smallest useful spec

Only `solution` and `features` are written; every option takes its default. Start here if you have never used the tool.

| Option | Value |
|---|---|
| `adapter` | `mediator` (default) |
| `persistence` | `in-memory` (default) |
| `architecture` | `clean-architecture` (default) |
| `apiStyle` | `minimal-api` (default) |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `manual` (default) |

Spec: [`solution.yaml`](solution.yaml). Generated solution: [`TodoApi/`](../../generated-samples/TodoApi/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply solution.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd generated-samples/TodoApi
dotnet build
dotnet test
dotnet run --project src/TodoApi.Api    # http://localhost:23134/swagger
```

## What to look at

- `solution.yaml`: the whole input
- `TodoApi/src/TodoApi.Application/Features/Todos/`: one folder per operation: command or query, handler, validator, mappings, request/response contracts
- `TodoApi/src/TodoApi.Api/Features/Todos/`: one endpoint class per operation
- `TodoApi/src/TodoApi.Domain/Entities/Todo.cs`: the entity, implementing `IEntity`, `IAudit` and `ICorrelation`
- `TodoApi/src/TodoApi.Api/Program.cs`: startup stays a few lines and never changes as features grow

## Routes

```
GET    /api/v1/todos
POST   /api/v1/todos
DELETE /api/v1/todos/{id}
GET    /api/v1/todos/{id}
PUT    /api/v1/todos/{id}
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/minimal/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
