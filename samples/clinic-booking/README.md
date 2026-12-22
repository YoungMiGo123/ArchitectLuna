# Clinic booking (domain sample): Mediator, EF Core + PostgreSQL

A booking API: patients, practitioners, and appointments with notes. Clean Architecture, minimal APIs, PostgreSQL with tables created at startup. Shows date and time types, a phone-number regex (written with C#'s `@"..."` so the backslash survives), a range rule, two entities in one feature, links between entities (`references`), fields only a command can set (`readOnly`), and bespoke cancel/reschedule commands and slot/appointment queries that say what they return (`returns`, `collection`, `paged`).

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `efcore-postgres` |
| `architecture` | `clean-architecture` |
| `apiStyle` | `minimal-api` |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `on-startup` |

Spec: [`solution.yaml`](solution.yaml). Generated solution: [`ClinicBooking/`](../../generated-samples/ClinicBooking/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply solution.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd generated-samples/ClinicBooking
dotnet build
docker compose up --build        # PostgreSQL plus the API on http://localhost:26671/swagger
```

Without Docker, start PostgreSQL yourself, set `ConnectionStrings__Default` to point at it, and run
`dotnet run --project src/ClinicBooking.Migrations` (creates the tables), then `dotnet run --project src/ClinicBooking.Api`.

With the database running, `dotnet test` runs the generated tests.

Send times in UTC (`...Z`); see [troubleshooting](../../docs/guide/troubleshooting.md#building-and-running-the-generated-solution).

## What to look at

- `ClinicBooking/src/ClinicBooking.Application/Features/Appointments/`: CRUD for two entities plus four bespoke operations. Their handlers have the DbContext ready; only the body is yours to write
- `ClinicBooking/src/ClinicBooking.Infrastructure/Configurations/AppointmentConfiguration.cs`: the foreign keys that come from `references`
- `ClinicBooking/src/ClinicBooking.Infrastructure/ClinicBookingDbContext.cs`: one `DbSet` per entity
- `ClinicBooking/src/ClinicBooking.Application/Features/Patients/CreatePatient/CreatePatientValidator.cs`: the regex and the automatic email rule

## Routes

```
GET    /api/v1/appointments
POST   /api/v1/appointments
GET    /api/v1/appointments/appointment-notes
POST   /api/v1/appointments/appointment-notes
DELETE /api/v1/appointments/appointment-notes/{id}
GET    /api/v1/appointments/appointment-notes/{id}
PUT    /api/v1/appointments/appointment-notes/{id}
GET    /api/v1/appointments/find-available-slots
GET    /api/v1/appointments/list-patient-appointments/{patientId}
DELETE /api/v1/appointments/{id}
GET    /api/v1/appointments/{id}
PUT    /api/v1/appointments/{id}
PUT    /api/v1/appointments/{id}/cancel-appointment
PUT    /api/v1/appointments/{id}/reschedule-appointment
GET    /api/v1/patients
POST   /api/v1/patients
GET    /api/v1/patients/find-patient-by-email
DELETE /api/v1/patients/{id}
GET    /api/v1/patients/{id}
PUT    /api/v1/patients/{id}
GET    /api/v1/practitioners
POST   /api/v1/practitioners
DELETE /api/v1/practitioners/{id}
GET    /api/v1/practitioners/{id}
PUT    /api/v1/practitioners/{id}
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/clinic-booking/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
