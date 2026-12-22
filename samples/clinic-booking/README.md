# Clinic booking (domain sample): Mediator, EF Core + PostgreSQL

A booking API: patients, practitioners, and appointments with notes. Clean Architecture, minimal APIs, PostgreSQL with tables created at startup. Shows date and time types, a phone-number regex (written with C#'s `@"..."` so the backslash survives), a range rule, two entities in one feature, and bespoke cancel/reschedule commands and slot/appointment queries.

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `efcore-postgres` |
| `architecture` | `clean-architecture` |
| `apiStyle` | `minimal-api` |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `on-startup` |

Spec: [`clinic-booking.yaml`](clinic-booking.yaml). Generated solution: [`ClinicBooking/`](ClinicBooking/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply clinic-booking.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd samples/clinic-booking/ClinicBooking
dotnet build
docker compose up --build        # PostgreSQL plus the API on http://localhost:8080/swagger
```

Without Docker, start PostgreSQL yourself, set `ConnectionStrings__Default` to point at it, and run
`dotnet run --project src/ClinicBooking.Api`. The API creates its tables when it starts.

With the database running, `dotnet test` runs the generated tests.

**Known issue:** started against a database, this solution currently stops with `Could not load file or assembly 'Microsoft.EntityFrameworkCore.Relational, Version=10.0.16.0'`, a package-version bug in the tool. Until it's fixed, run `dotnet add src/ClinicBooking.Api package Microsoft.EntityFrameworkCore.Relational --version 10.0.16` once. With that, it was run against PostgreSQL 16: tables created at startup, CRUD, paging and validation all work. Send times in UTC (`...Z`); see [troubleshooting](../../docs/guide/troubleshooting.md#building-and-running-the-generated-solution).

## What to look at

- `ClinicBooking/src/ClinicBooking.Application/Features/Appointments/`: CRUD for two entities plus four bespoke operations
- `ClinicBooking/src/ClinicBooking.Infrastructure/ClinicBookingDbContext.cs`: one `DbSet` per entity
- `ClinicBooking/src/ClinicBooking.Application/Features/Patients/CreatePatient/CreatePatientValidator.cs`: the regex and the automatic email rule

## Routes

```
GET    /api/appointments
POST   /api/appointments
GET    /api/appointments/appointment-notes
POST   /api/appointments/appointment-notes
DELETE /api/appointments/appointment-notes/{id}
GET    /api/appointments/appointment-notes/{id}
PUT    /api/appointments/appointment-notes/{id}
GET    /api/appointments/find-available-slots
GET    /api/appointments/list-patient-appointments/{patientId}
DELETE /api/appointments/{id}
GET    /api/appointments/{id}
PUT    /api/appointments/{id}
PUT    /api/appointments/{id}/cancel-appointment
PUT    /api/appointments/{id}/reschedule-appointment
GET    /api/patients
POST   /api/patients
GET    /api/patients/find-patient-by-email
DELETE /api/patients/{id}
GET    /api/patients/{id}
PUT    /api/patients/{id}
GET    /api/practitioners
POST   /api/practitioners
DELETE /api/practitioners/{id}
GET    /api/practitioners/{id}
PUT    /api/practitioners/{id}
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/clinic-booking/clinic-booking.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
