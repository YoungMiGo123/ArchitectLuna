#!/usr/bin/env bash
# AutoWorkshop: a car-service API built from nothing with ArchitectLuna, then grown the way a team grows
# one: new entities and links, fields added, made required, narrowed, renamed and removed, with handlers
# written by hand in between. .NET 11, EF Core, PostgreSQL. samples/regenerate.sh runs this in an empty
# folder with `architect-luna` on PATH. solution.yaml stays the same; steps/<n>/features/ holds the feature
# files of each round, copied into features/ as you would edit them (features/ as committed is round 6).
# Needs the .NET 11 SDK.
set -euo pipefail

say() { printf '\n=== %s\n' "$*"; }
root=AutoWorkshop
app=$root/src/$root.Application/Features

use_step() { rm -rf features; mkdir features; cp steps/"$1"/features/*.yaml features/; }

# Puts steps/handlers/<Name>.txt into the handler-body region of <Feature>/<Name>/<Name>Handler.cs: the
# code a developer writes. Everything else in the solution is the tool's.
write_handler() {
  local file="$app/$1/$2/$2Handler.cs"
  BODY="$(cat steps/handlers/"$2".txt)" perl -0pi -e 's|(// <architect:region name="handler-body">\n).*?(\n\s*// </architect:region>)|$1$ENV{BODY}$2|s' "$file"
  grep -q "NotImplementedException" "$file" && { echo "handler $2 still a stub" >&2; exit 1; } || true
}

build() { dotnet build "$root" -nologo -v q 2>&1 | tail -n 3; }

say "Round 1: customers, vehicles (linked to a customer) and service jobs (linked to a vehicle)"
use_step 1
architect-luna apply solution.yaml
write_handler Vehicles ListVehiclesForCustomer
write_handler ServiceJobs ListJobsForVehicle
write_handler ServiceJobs StartJob
write_handler ServiceJobs CompleteJob
build

say "Round 2: parts and the parts used on a job; Phone made required, Year narrowed to short, new required fields"
# plan names what existing rows get (existing-rows-filled); apply's migration says EF Core may lose data (int -> short).
use_step 2
architect-luna plan solution.yaml
architect-luna apply solution.yaml
write_handler ServiceJobs GetJobCost
# The round-1 handlers use From and Projection, so the new Vehicle and ServiceJob fields didn't break them.
build

say "Round 3: Phone renamed to MobileNumber (data kept), Vehicle.Model removed, mechanics linked to jobs"
use_step 3
if architect-luna apply solution.yaml; then
  echo "expected apply to refuse removing Vehicle.Model without --allow-removals" >&2
  exit 1
fi
architect-luna apply solution.yaml --allow-removals
latest_migration() { ls "$root"/src/$root.Migrations/Migrations/[0-9]*_*.cs | grep -v Designer | sort | tail -n 1; }
migration="$(latest_migration)"
grep -q 'newName: "MobileNumber"' "$migration"                    # renamed, not dropped and added
grep -q 'name: "IX_ServiceJobs_BookedFor"' "$migration"            # index: true
build

say "Round 4: two optional fields; every hand-written handler still builds"
use_step 4
architect-luna apply solution.yaml
build
test "$(ls "$root"/src/$root.Migrations/Migrations/*.cs | grep -vc -e Designer -e Snapshot)" -eq 4  # Initial + one per round

say "Round 5: Mechanic renamed to Technician (table and rows kept), its name gets a shorter maximum length"
# A hand edit in one of the entity's own handlers, which the rename carries to the renamed file.
perl -0pi -e 's|(// <architect:region name="handler-body">\n)|$1        // Hand-written: this note moves with the handler when the entity is renamed.\n|' \
  "$app/Mechanics/CreateMechanic/CreateMechanicHandler.cs"
use_step 5
architect-luna plan solution.yaml      # renamed: entity Mechanics.Mechanic -> Technician; column-shortened
architect-luna apply solution.yaml     # no --allow-removals: a rename isn't a removal
migration="$(latest_migration)"
case "$migration" in *_RenameMechanicToTechnician.cs) ;; *) echo "unexpected migration $migration" >&2; exit 1 ;; esac
grep -q 'newName: "Technicians"' "$migration"                       # RenameTable, not DropTable + CreateTable
if grep -q 'DropTable' "$migration"; then echo "the rename dropped a table" >&2; exit 1; fi
grep -q 'name: "FK_ServiceJobs_Technicians_MechanicId"' "$migration"  # the link follows the table
grep -q 'character varying(120)' "$migration"                        # MaximumLength sizes the column
grep -q "this note moves with the handler" "$app/Mechanics/CreateTechnician/CreateTechnicianHandler.cs"
test ! -e "$app/Mechanics/CreateMechanic"
build
test "$(ls "$root"/src/$root.Migrations/Migrations/*.cs | grep -vc -e Designer -e Snapshot)" -eq 5

say "Round 6: the hand-written 'list X for Y' queries go; every list filters by its links (GET /vehicles?customerId=)"
# ListVehiclesForCustomer and ListJobsForVehicle were written by hand in round 1. GetAllVehicles now takes
# ?customerId= and GetAllServiceJobs ?vehicleId= and ?mechanicId=, so removing them loses nothing.
use_step 6
if architect-luna apply solution.yaml; then
  echo "expected apply to refuse removing the two queries without --allow-removals" >&2
  exit 1
fi
architect-luna apply solution.yaml --allow-removals
grep -q 'Guid? CustomerId = null' "$app/Vehicles/GetAllVehicles/GetAllVehiclesQuery.cs"
grep -q 'Guid? VehicleId = null, Guid? MechanicId = null' "$app/ServiceJobs/GetAllServiceJobs/GetAllServiceJobsQuery.cs"
build
test "$(ls "$root"/src/$root.Migrations/Migrations/*.cs | grep -vc -e Designer -e Snapshot)" -eq 5  # round 6 changes no table
