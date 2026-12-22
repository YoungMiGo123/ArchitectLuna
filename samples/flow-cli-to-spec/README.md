# Flow: build command by command, then export a spec

Before spec files, a solution was built with one command per change. This sample does exactly
that, then runs `spec export` to write the spec that describes the result, and applies that spec
to prove it matches. Use the same two commands to bring any older solution under a spec.

It also shows the command-line spelling of the options: `new api` with `--adapter wolverine
--persistence in-memory --architecture vertical-slice --api-style controllers`.

[`recipe.sh`](recipe.sh) has the commands; [`samples/regenerate.sh`](../regenerate.sh) runs it in an
empty folder. [`WarrantyService/`](../../generated-samples/WarrantyService/) is the result. Look at:

- [`WarrantyService/architect.yaml`](../../generated-samples/WarrantyService/architect.yaml): the exported spec. CRUD
  operations aren't listed (the entity produces them), fields without rules use the short form, and
  every option is written out. Its first line points editors at
  `architect-luna.spec.schema.json`, which `spec export` writes next to it for autocomplete.
- `WarrantyService/.architect/model.yaml`: the internal model the commands built.

## The commands

```bash
architect-luna new api WarrantyService \
  --adapter wolverine --persistence in-memory --architecture vertical-slice --api-style controllers --no-format
cd WarrantyService
architect-luna add feature Claims
architect-luna add entity Claims WarrantyClaim \
  --field ProductSerial:string --field PurchasedOn:DateOnly --field CustomerEmail:string \
  --rule "ProductSerial:MaximumLength(40)"
architect-luna add command Claims ApproveClaim --kind update --field ApprovedBy:Guid
architect-luna add query Claims FindClaimsBySerial --param ProductSerial:string
architect-luna generate
architect-luna add field Claims WarrantyClaim ReportedFault:string
architect-luna spec export
architect-luna apply architect.yaml
```

## What the tool printed

```
Created WarrantyService at <folder>/WarrantyService (adapter: wolverine, persistence: in-memory, 
architecture: vertical-slice, api-style: controllers, database apply mode: manual, framework: net10.0, solution format: 
slnx).
Added feature 'Claims'.
Added entity 'WarrantyClaim' to feature 'Claims' with full CRUD: CreateWarrantyClaim, UpdateWarrantyClaim, 
DeleteWarrantyClaim, GetWarrantyClaimById, GetAllWarrantyClaims.
Added command 'ApproveClaim' to feature 'Claims'.
Added query 'FindClaimsBySerial' to feature 'Claims'.
Generated 43 file(s) using the 'wolverine' adapter (persistence: InMemory).
Added field 'ReportedFault' to entity 'WarrantyClaim' in feature 'Claims'.
Generated 43 file(s) using the 'wolverine' adapter (persistence: InMemory).
Wrote <folder>/WarrantyService/architect.yaml. Run 'architect-luna apply' on it after editing to update the 
solution.
Generated 43 file(s) using the 'wolverine' adapter (persistence: InMemory).
WarrantyService already matches architect.yaml; regenerated with no model changes.
To write by hand: 2 bespoke handler(s) start as stubs that throw NotImplementedException (answer 500) until you fill 
their 'handler-body' region: Claims.FindClaimsBySerial, Claims.ApproveClaim.
Next: dotnet build "<folder>/WarrantyService" && dotnet test "<folder>/WarrantyService"
```

The last line is the proof: the exported spec describes the solution exactly. From here on, edit
`architect.yaml` and apply it instead of using `add ...` commands.

## Routes

```
GET    /api/v1/claims
POST   /api/v1/claims
GET    /api/v1/claims/find-claims-by-serial
DELETE /api/v1/claims/{id}
GET    /api/v1/claims/{id}
PUT    /api/v1/claims/{id}
PUT    /api/v1/claims/{id}/approve-claim
```

More in [workflows](../../docs/guide/workflows.md#bring-an-existing-project-over-spec-export).
