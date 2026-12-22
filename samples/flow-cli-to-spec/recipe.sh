#!/usr/bin/env bash
# Flow sample: build a solution one command at a time (the way projects were built before spec
# files), then turn it into a spec with `spec export` and prove the spec matches with `apply`.
# samples/regenerate.sh runs this in an empty folder with `architect-luna` on PATH.
set -euo pipefail

# 1. Scaffold an empty solution. --no-format skips `dotnet format` here; generate formats later.
architect-luna new api WarrantyService \
  --adapter wolverine --persistence in-memory --architecture vertical-slice --api-style controllers --no-format
cd WarrantyService

# 2. A feature, then an entity with fields and a rule. The entity gives full CRUD.
architect-luna add feature Claims
architect-luna add entity Claims WarrantyClaim \
  --field ProductSerial:string \
  --field PurchasedOn:DateOnly \
  --field CustomerEmail:string \
  --rule "ProductSerial:MaximumLength(40)"

# 3. A bespoke command and query next to the CRUD.
architect-luna add command Claims ApproveClaim --kind update --field ApprovedBy:Guid
architect-luna add query Claims FindClaimsBySerial --param ProductSerial:string

# 4. Render the model into C#.
architect-luna generate

# 5. Add a field later: `add field` updates the model and regenerates in one go.
architect-luna add field Claims WarrantyClaim ReportedFault:string

# 6. Write the spec that describes this solution (architect.yaml in the solution root)...
architect-luna spec export

# 7. ...and apply it back. Nothing changes, which proves the spec captures the whole solution.
#    From here on, edit architect.yaml and run this same command instead of `add ...`.
architect-luna apply architect.yaml
