# AutoWorkshop: built from scratch, then grown over six rounds

A car-service workshop API (customers, their vehicles, service jobs, parts used on a job, mechanics)
made with ArchitectLuna alone, on **.NET 11, EF Core and PostgreSQL**, run through the Aspire AppHost.
It is the sample that found the gaps in [plan 017](../../docs/plans/017-evolving-a-solution-safely.md),
and now proves them fixed: a team's usual changes, applied one round at a time, with hand-written
handlers that keep building and a database that keeps its data.

[`recipe.sh`](recipe.sh) does it; [`samples/regenerate.sh`](../regenerate.sh) runs it in an empty folder.
`solution.yaml` holds the settings and `include: [features]`; each round copies its feature files from
[`steps/<n>/features/`](steps/) into `features/`, as you would edit them. [`features/`](features/) holds the
spec as it stands after round 6. The only code not written by the tool
is in [`steps/handlers/`](steps/handlers/): the bodies of five bespoke handlers, put in their
`handler-body` regions.

| Round | What changes | What it shows |
|---|---|---|
| 1 | Customers, Vehicles (`references: Customer`), ServiceJobs (`references: Vehicle`, a `Status` enum with a default, `readOnly` fields, `StartJob`/`CompleteJob`, `ListJobsForVehicle`) | four handlers written with `XResult.From(entity)` and `XResult.Projection` |
| 2 | Parts; a `JobPart` entity linking jobs and parts; `PreferredContact` enum; `Phone` made required; `Year` from `int` to `short` with a range rule; new required `Mileage` and `Vin`; `GetJobCost` returning its own fields | `plan` warns what existing rows get (`existing-rows-filled`); the migration says EF Core may lose data; the round-1 handlers still build although Vehicle and ServiceJob gained fields |
| 3 | `Phone` renamed to `MobileNumber` with `renamedFrom: Phone`; `Vehicle.Model` removed; `index: true` on `BookedFor`; Mechanics and an optional `MechanicId` link | the removal needs `--allow-removals`, the rename doesn't; the migration renames the column (data kept) and adds the index |
| 4 | two optional fields | every handler still builds; one migration per round |
| 5 | `Mechanic` renamed to `Technician` with `renamedFrom: Mechanic` (`MechanicId` now `references: Technician`); its `FullName` gets `MaximumLength(120)` | no `--allow-removals`; `plan` says `renamed: entity Mechanics.Mechanic -> Technician` and warns `column-shortened`; the migration `RenameMechanicToTechnician` renames the table, its key and the link to it (rows kept) and sizes `FullName` to `varchar(120)`; a hand edit in `CreateMechanicHandler` moves to `CreateTechnicianHandler` |
| 6 | `ListVehiclesForCustomer` and `ListJobsForVehicle` removed | every list filters by its links (`GET /api/v1/vehicles?customerId=`, `GET /api/v1/service-jobs?vehicleId=`), so the two hand-written queries aren't needed; the removal needs `--allow-removals`, and their handlers are kept in `.architect/removed/`; no table changes, so no migration |

[`AutoWorkshop/`](../../generated-samples/AutoWorkshop/) is the solution after round 6. Run it:

```bash
dotnet run --project generated-samples/AutoWorkshop/src/AutoWorkshop.AppHost   # PostgreSQL in Docker, the migrations, the API
```

The AppHost runs the Migrations project (all five migrations) before the API starts. Then, for example:
`POST /api/v1/customers`, `POST /api/v1/vehicles`, `POST /api/v1/service-jobs`,
`PUT /api/v1/service-jobs/{id}/start-job`, `GET /api/v1/service-jobs/get-job-cost/{id}` and
`GET /api/v1/vehicles?customerId={customerId}`.

Needs the .NET 11 SDK and, to run it, Docker.
