#!/usr/bin/env bash
LUNA_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"   # the ArchitectLuna repo; build it first: dotnet build ArchitectLuna.slnx
# Proves the luna-audit pack end to end: applies membership.yaml, builds and tests the solution,
# runs it on PostgreSQL, and shows with curl and psql that creates, updates and (soft) deletes of
# audited entities write audit rows in the same transaction, that excluded fields and non-audited
# entities write nothing, that the history endpoints read the trail back, and that retention deletes
# old rows. Then applies and builds the spec with Wolverine, vertical slice, controllers and SQL
# Server, shows apply adding the migration when the pack joins an existing solution, and checks the
# errors for an unsupported persistence and two broken specs. Exits non-zero on any failure.
#
#   ./prove.sh                      (LUNA="architect-luna" to use an installed CLI)
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
LUNA="${LUNA:-dotnet $LUNA_REPO/src/ArchitectLuna.Cli/bin/Debug/net10.0/architect-luna.dll}"
WORK=/tmp/luna-audit/prove
APP=Membership
SOL="$WORK/$APP"
PG=luna-luna-audit-pg
PG_PORT=55434
API_PORT=5114
API="http://127.0.0.1:$API_PORT"
CONN="Host=127.0.0.1;Port=$PG_PORT;Database=membership;Username=postgres;Password=postgres"
TABLE=AuditTrail
API_PID=""

step() { printf '\n== %s\n' "$*"; }
fail() { printf 'FAIL: %s\n' "$*" >&2; exit 1; }
pass() { printf '  ok: %s\n' "$*"; }

cleanup() {
  [[ -n "$API_PID" ]] && kill "$API_PID" 2>/dev/null || true
  docker rm -f "$PG" >/dev/null 2>&1 || true
}
trap cleanup EXIT

# call USER METHOD PATH [JSON]: as X-Demo-User USER; sets STATUS and BODY.
call() {
  local user=$1 method=$2 path=$3 data=${4:-}
  local args=(-s -o "$WORK/body.json" -w '%{http_code}\n' -X "$method" "$API$path" -H "X-Demo-User: $user" -H "X-Correlation-ID: prove-$method-$user")
  [[ -n "$data" ]] && args+=(-H 'Content-Type: application/json' --data "$data")
  read -r STATUS < <(curl "${args[@]}")
  BODY="$(cat "$WORK/body.json")"
  printf '  %s %s %s -> %s %s\n' "$user" "$method" "$path" "$STATUS" "$(echo "$BODY" | head -c 160)"
}
# json KEY...: a value of the last response body (list indexes as numbers), as JSON.
json() { echo "$BODY" | python3 -c "import json,sys; d=json.load(sys.stdin)
for k in sys.argv[1:]: d=d[int(k)] if isinstance(d, list) else d[k]
print(d if isinstance(d, str) else json.dumps(d))" "$@"; }
sql() { docker exec "$PG" psql -U postgres -d membership -tAc "$1"; }
rows() { sql "select count(*) from \"$TABLE\" where \"EntityType\" = '$1'${2:+ and \"EntityId\" = '$2'}"; }
latest() { sql "select \"$2\" from \"$TABLE\" where \"EntityId\" = '$1' order by \"OccurredAt\" desc, \"Id\" desc limit 1"; }

step "apply $HERE/membership.yaml"
rm -rf "$WORK" && mkdir -p "$WORK"
(cd "$HERE" && $LUNA apply membership.yaml --output "$WORK") | tail -16
for f in \
  src/$APP.Infrastructure/Auditing/AuditEntry.cs \
  src/$APP.Infrastructure/Auditing/AuditEntryConfiguration.cs \
  src/$APP.Infrastructure/Auditing/AuditSaveChangesInterceptor.cs \
  src/$APP.Infrastructure/Auditing/AuditedEntities.cs \
  src/$APP.Infrastructure/Auditing/AuditTrail.cs \
  src/$APP.Infrastructure/Auditing/AuditRetentionService.cs \
  src/$APP.Infrastructure/Auditing/AuditRegistration.cs \
  src/$APP.Application/Common/Auditing/IAuditTrail.cs \
  src/$APP.Api/Common/Auditing/AuditHistoryEndpoints.cs \
  src/$APP.Api/PackRegistrations.cs; do
  [[ -f "$SOL/$f" ]] || fail "apply did not write $f"
done
grep -q "name: \"$TABLE\"" "$SOL"/src/$APP.Migrations/Migrations/*_Initial.cs || fail "the Initial migration does not create $TABLE"
grep -q '"Plan"' "$SOL/src/$APP.Infrastructure/Auditing/AuditedEntities.cs" || fail "Plan should be audited"
grep -q 'Visit' "$SOL/src/$APP.Infrastructure/Auditing/AuditedEntities.cs" && fail "Visit should not be audited"
pass "the pack's files are there; apply's Initial migration creates the $TABLE table"

step "the sample's stand-in for sign-in: X-Demo-User becomes the signed-in user (sample code, not the pack's)"
cat > "$SOL/src/$APP.Api/DemoSignIn.cs" <<'CS'
using System.Security.Claims;

[assembly: HostingStartup(typeof(Membership.Api.DemoSignIn))]

namespace Membership.Api;

/// <summary>
/// Sample only (packs/samples/luna-audit/prove.sh): signs each request in as its X-Demo-User header,
/// standing in for real authentication so the audit trail has someone to record.
/// </summary>
public sealed class DemoSignIn : IHostingStartup
{
    public void Configure(IWebHostBuilder builder) =>
        builder.ConfigureServices(services => services.AddTransient<IStartupFilter, SignInFilter>());

    private sealed class SignInFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (context.Request.Headers["X-Demo-User"] is [{ Length: > 0 } user])
                {
                    context.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, user) }, "demo"));
                }

                await nextMiddleware(context);
            });
            next(app);
        };
    }
}
CS
pass "written"

step "dotnet build and dotnet test"
dotnet build "$SOL" -nologo -v q 2>&1 | tee "$WORK/build.log" | grep -E "warning|error|Build succeeded" | sort -u || true
grep -q "Build succeeded" "$WORK/build.log" || fail "build failed"
if grep -E "warning" "$WORK/build.log" | grep -qE "Auditing|PackRegistrations"; then fail "the pack's files have build warnings"; fi
pass "builds; no warnings in the pack's files"
dotnet test "$SOL" -nologo -v q 2>&1 | tee "$WORK/test.log" | grep -E "Passed!|Failed!|error" || true
grep -q "Failed!" "$WORK/test.log" && fail "tests failed"
grep -q "Passed!" "$WORK/test.log" || fail "no tests ran"
pass "tests pass"

step "PostgreSQL on port $PG_PORT, migrations"
docker rm -f "$PG" >/dev/null 2>&1 || true
docker run -d --name "$PG" -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=membership -p "$PG_PORT:5432" postgres:17 >/dev/null
for _ in $(seq 1 60); do docker exec "$PG" pg_isready -U postgres -d membership >/dev/null 2>&1 && break; sleep 1; done
sleep 2
ConnectionStrings__Default="$CONN" dotnet run --project "$SOL/src/$APP.Migrations" >"$WORK/migrations.log" 2>&1 || { cat "$WORK/migrations.log"; fail "migrations failed"; }
[[ "$(sql "select data_type from information_schema.columns where table_name = '$TABLE' and column_name = 'Changes'")" == "jsonb" ]] || fail "Changes should be jsonb"
pass "migrations ran; $TABLE exists with Changes as jsonb"

step "retention (retentionDays: 365): an entry from 400 days ago and one from 10 days ago, before the Api starts"
OLD=00000000-0000-0000-0000-0000000000a1
RECENT=00000000-0000-0000-0000-0000000000a2
sql "insert into \"$TABLE\" (\"Id\", \"EntityType\", \"EntityId\", \"Action\", \"Changes\", \"OccurredAt\") values
     ('$OLD', 'Plan', gen_random_uuid(), 'Created', '[]', now() - interval '400 days'),
     ('$RECENT', 'Plan', gen_random_uuid(), 'Created', '[]', now() - interval '10 days')" >/dev/null

step "start the Api on $API_PORT"
ASPNETCORE_ENVIRONMENT=Development ConnectionStrings__Default="$CONN" \
  dotnet run --no-build --project "$SOL/src/$APP.Api" --urls "$API" >"$WORK/api.log" 2>&1 &
API_PID=$!
for _ in $(seq 1 60); do curl -sf "$API/health/ready" >/dev/null 2>&1 && break; sleep 1; done
curl -sf "$API/health/ready" >/dev/null || { tail -40 "$WORK/api.log"; fail "the Api did not start"; }
for _ in $(seq 1 20); do [[ "$(sql "select count(*) from \"$TABLE\" where \"Id\" = '$OLD'")" == 0 ]] && break; sleep 0.5; done
[[ "$(sql "select count(*) from \"$TABLE\" where \"Id\" = '$OLD'")" == 0 ]] || fail "the 400-day-old entry should be deleted at startup"
[[ "$(sql "select count(*) from \"$TABLE\" where \"Id\" = '$RECENT'")" == 1 ]] || fail "the 10-day-old entry should be kept"
sql "delete from \"$TABLE\"" >/dev/null
pass "the 400-day-old entry was deleted at startup, the 10-day-old one kept"

step "1. create a member (audited, PasswordHash excluded)"
call alice POST /api/v1/members '{"fullName":"Ada Lovelace","email":"ada@example.com","tier":"Basic","passwordHash":"s3cr3t-hash-1"}'
[[ "$STATUS" == 201 ]] || fail "create answered $STATUS"
MEMBER=$(json payload id)
[[ "$(rows Member "$MEMBER")" == 1 ]] || fail "one audit row expected after create"
[[ "$(latest "$MEMBER" Action)" == Created ]] || fail "action should be Created"
[[ "$(latest "$MEMBER" UserId)" == alice ]] || fail "who should be alice"
[[ "$(latest "$MEMBER" CorrelationId)" == prove-POST-alice ]] || fail "the correlation id should be the request's"
echo "  Changes: $(latest "$MEMBER" Changes)"
[[ "$(sql "select count(*) from jsonb_array_elements((select \"Changes\" from \"$TABLE\" where \"EntityId\" = '$MEMBER')) c where c->>'field' in ('FullName','Email','Tier') and c ? 'new' and not c ? 'old'")" == 3 ]] \
  || fail "Created should hold FullName, Email and Tier with their new values"
pass "Created by alice, FullName/Email/Tier new values, correlation id kept"

step "2. update: email and tier change (and the password, which is excluded)"
call bob PUT "/api/v1/members/$MEMBER" '{"fullName":"Ada Lovelace","email":"ada@lovelace.dev","tier":"Gold","passwordHash":"s3cr3t-hash-2"}'
[[ "$STATUS" == 200 || "$STATUS" == 204 ]] || fail "update answered $STATUS"
[[ "$(rows Member "$MEMBER")" == 2 ]] || fail "two audit rows expected after the update"
echo "  Changes: $(latest "$MEMBER" Changes)"
[[ "$(sql "select (\"Changes\" @> '[{\"field\":\"Email\",\"old\":\"ada@example.com\",\"new\":\"ada@lovelace.dev\"},{\"field\":\"Tier\",\"old\":\"Basic\",\"new\":\"Gold\"}]' and jsonb_array_length(\"Changes\") = 2) from \"$TABLE\" where \"EntityId\" = '$MEMBER' and \"Action\" = 'Updated'")" == t ]] \
  || fail "Updated should hold exactly Email and Tier, old -> new"
[[ "$(latest "$MEMBER" UserId)" == bob ]] || fail "who should be bob"
pass "Updated by bob: Email ada@example.com -> ada@lovelace.dev, Tier Basic -> Gold, nothing else"

step "3. update that changes only the excluded field"
call bob PUT "/api/v1/members/$MEMBER" '{"fullName":"Ada Lovelace","email":"ada@lovelace.dev","tier":"Gold","passwordHash":"s3cr3t-hash-3"}'
[[ "$STATUS" == 200 || "$STATUS" == 204 ]] || fail "update answered $STATUS"
[[ "$(sql "select \"PasswordHash\" from \"Members\" where \"Id\" = '$MEMBER'")" == s3cr3t-hash-3 ]] || fail "the password should have changed"
[[ "$(rows Member "$MEMBER")" == 2 ]] || fail "a change of only an excluded field must write no audit row"
pass "the password changed and no audit row was written"

step "4. same transaction: a create the database refuses (duplicate email) leaves no audit row"
BEFORE=$(rows Member)
call alice POST /api/v1/members '{"fullName":"Someone Else","email":"ada@lovelace.dev","tier":"Basic","passwordHash":"x"}'
[[ "$STATUS" == 409 ]] || fail "a duplicate email should answer 409, got $STATUS"
[[ "$(rows Member)" == "$BEFORE" ]] || fail "the refused create must not leave an audit row"
pass "409, and still $BEFORE Member audit rows"

step "5. delete (Member is soft-deleted: counts as Deleted)"
call carol DELETE "/api/v1/members/$MEMBER"
[[ "$STATUS" == 204 || "$STATUS" == 200 ]] || fail "delete answered $STATUS"
[[ "$(sql "select \"IsDeleted\" from \"Members\" where \"Id\" = '$MEMBER'")" == t ]] || fail "the row should be soft-deleted"
[[ "$(latest "$MEMBER" Action)" == Deleted ]] || fail "a soft delete should be audited as Deleted"
[[ "$(latest "$MEMBER" UserId)" == carol ]] || fail "who should be carol"
echo "  Changes: $(latest "$MEMBER" Changes)"
[[ "$(sql "select count(*) from jsonb_array_elements((select \"Changes\" from \"$TABLE\" where \"EntityId\" = '$MEMBER' and \"Action\" = 'Deleted')) c where c ? 'old' and not c ? 'new'")" == 3 ]] \
  || fail "Deleted should hold the last values of FullName, Email and Tier"
pass "Deleted by carol, with the last values"

step "6. the excluded field is nowhere in the trail"
[[ "$(sql "select count(*) from \"$TABLE\" where \"Changes\"::text like '%PasswordHash%' or \"Changes\"::text like '%s3cr3t%'")" == 0 ]] || fail "PasswordHash leaked into the trail"
pass "no PasswordHash, no hash value"

step "7. the history endpoint"
call dave GET "/api/v1/members/$MEMBER/history"
[[ "$STATUS" == 200 ]] || fail "history answered $STATUS"
[[ "$(json payload totalCount)" == 3 ]] || fail "three entries expected"
[[ "$(json payload items 0 action) $(json payload items 1 action) $(json payload items 2 action)" == "Deleted Updated Created" ]] || fail "newest first: Deleted, Updated, Created"
[[ "$(json payload items 0 userId) $(json payload items 1 userId) $(json payload items 2 userId)" == "carol bob alice" ]] || fail "who: carol, bob, alice"
[[ "$(json payload items 1 changes 0 field)" == Email && "$(json payload items 1 changes 0 old)" == ada@example.com && "$(json payload items 1 changes 0 new)" == ada@lovelace.dev ]] \
  || fail "the update's Email change should read old -> new"
call dave GET "/api/v1/members/$MEMBER/history?page=2&pageSize=1"
[[ "$(json payload items 0 action) $(json payload totalCount) $(json payload page)" == "Updated 3 2" ]] || fail "paging: page 2 of size 1 is the update"
call dave GET "/api/v1/members/$MEMBER/history?pageSize=0"
[[ "$STATUS" == 400 ]] || fail "pageSize=0 should answer 400"
pass "3 entries newest first with who and old -> new; paging works; bad paging is 400"

step "8. a nested entity (Address, audited: true) has its history under its own route"
call erin POST /api/v1/members '{"fullName":"Grace Hopper","email":"grace@example.com","tier":"Gold","passwordHash":"x"}'
MEMBER2=$(json payload id)
call erin POST /api/v1/members/addresses "{\"memberId\":\"$MEMBER2\",\"line1\":\"1 Main Road\",\"city\":\"Johannesburg\"}"
[[ "$STATUS" == 201 ]] || fail "create address answered $STATUS"
ADDRESS=$(json payload id)
call erin GET "/api/v1/members/addresses/$ADDRESS/history"
[[ "$STATUS" == 200 && "$(json payload totalCount)" == 1 && "$(json payload items 0 action)" == Created ]] || fail "the address history should have its Created entry"
pass "GET /api/v1/members/addresses/{id}/history"

step "9. Plan is audited without values (values: false)"
call frank POST /api/v1/plans '{"name":"Monthly","monthlyCents":49900}'
PLAN=$(json payload id)
call frank PUT "/api/v1/plans/$PLAN" '{"name":"Monthly","monthlyCents":54900}'
call frank GET "/api/v1/plans/$PLAN/history"
[[ "$(json payload totalCount)" == 2 ]] || fail "two plan entries expected"
[[ "$(json payload items 0 changes)" == '[{"field": "MonthlyCents"}]' ]] || fail "the update should name MonthlyCents only, without values: $(json payload items 0 changes)"
[[ "$(sql "select count(*) from \"$TABLE\" where \"EntityType\" = 'Plan' and (\"Changes\"::text like '%old%' or \"Changes\"::text like '%new%' or \"Changes\"::text like '%49900%')")" == 0 ]] || fail "no plan values may be stored"
pass "Plan: which fields changed, no values"

step "10. Visit is not audited"
call frank POST /api/v1/visits "{\"memberId\":\"$MEMBER2\",\"visitedAt\":\"2026-12-23T09:00:00Z\"}"
[[ "$STATUS" == 201 ]] || fail "create visit answered $STATUS"
[[ "$(sql "select count(*) from \"Visits\"")" == 1 ]] || fail "the visit should be stored"
[[ "$(rows Visit)" == 0 ]] || fail "a non-audited entity must write no audit row"
pass "the visit was stored and wrote no audit row"
echo "  the whole trail:"
sql "select \"EntityType\", \"Action\", coalesce(\"UserId\", '-'), \"Changes\" from \"$TABLE\" order by \"OccurredAt\", \"Id\"" | sed 's/^/    /'

step "stop the Api and PostgreSQL"
kill "$API_PID" 2>/dev/null || true
API_PID=""
docker rm -f "$PG" >/dev/null

# variant KEY VALUE: the sample spec with one setting changed (KEY "-": none), the pack by absolute path.
variant() {
  python3 - "$HERE/membership.yaml" "$1" "$2" "$HERE/../../luna-audit" <<'PY'
import re, sys
src, key, value, pack = sys.argv[1:]
text = open(src).read().replace("source: ../../luna-audit", "source: " + pack)
if key == "-":
    pass
elif re.search(r"^" + key + ":", text, re.M):
    text = re.sub(r"^" + key + r":.*$", key + ": " + value, text, flags=re.M)
else:
    text = text.replace("persistence: efcore-postgres\n", "persistence: efcore-postgres\n" + key + ": " + value + "\n")
sys.stdout.write(text)
PY
}

step "the other adapter, architecture, api style and database: apply + build"
for setting in "adapter wolverine" "architecture vertical-slice" "apiStyle controllers" "persistence efcore-sqlserver"; do
  read -r key value <<<"$setting"
  dir="$WORK/variants/$value"
  mkdir -p "$dir"
  variant "$key" "$value" > "$dir/membership.yaml"
  (cd "$dir" && $LUNA apply membership.yaml --output "$dir/out") > "$dir/apply.log" 2>&1 || { tail -20 "$dir/apply.log"; fail "apply failed with $key: $value"; }
  dotnet build "$dir/out/$APP" -nologo -v q > "$dir/build.log" 2>&1 || { grep -E "error" "$dir/build.log" | sort -u | head; fail "build failed with $key: $value"; }
  if grep -E "warning" "$dir/build.log" | grep -qE "Auditing|PackRegistrations"; then fail "pack warnings with $key: $value"; fi
  grep -rq "\"$TABLE\"" "$dir/out/$APP"/src/*.Migrations/Migrations/ || fail "no $TABLE migration with $key: $value"
  pass "$key: $value applies (with the $TABLE migration) and builds, no warnings in the pack's files"
done
grep -q 'HttpGet("api/v1/members/addresses/{id:guid}/history")' "$WORK/variants/controllers/out/$APP/src/$APP.Api/Common/Auditing/AuditHistoryController.cs" \
  || fail "controllers should get AuditHistoryController"
pass "apiStyle controllers gets AuditHistoryController instead of the minimal endpoints"

step "adding the pack to an existing solution: apply adds the migration"
dir="$WORK/variants/added-later"
mkdir -p "$dir"
python3 - "$HERE/membership.yaml" > "$dir/membership.yaml" <<'PY'
import re, sys
text = open(sys.argv[1]).read()
text = re.sub(r"packs:\n(  .*\n)+", "", text)
text = re.sub(r"^ *luna-audit/audited:.*\n( {10}.*\n)?", "", text, flags=re.M)
sys.stdout.write(text)
PY
(cd "$dir" && $LUNA apply membership.yaml --output "$dir/out") > "$dir/apply-1.log" 2>&1 || { tail "$dir/apply-1.log"; fail "apply without the pack failed"; }
grep -rq "\"$TABLE\"" "$dir/out/$APP"/src/*.Migrations/Migrations/ && fail "without the pack there should be no $TABLE"
variant - - > "$dir/membership.yaml"
(cd "$dir" && $LUNA apply membership.yaml --output "$dir/out") > "$dir/apply-2.log" 2>&1 || { tail "$dir/apply-2.log"; fail "apply with the pack failed"; }
grep -E "migration" "$dir/apply-2.log" | sed 's/^/  /'
grep -q "Added the EF Core migration" "$dir/apply-2.log" || fail "apply should add a migration when the pack is added"
grep -rlq "\"$TABLE\"" "$dir/out/$APP"/src/*.Migrations/Migrations/ || fail "the new migration should create $TABLE"
pass "the second apply added a migration that creates $TABLE"

step "a spec without EF Core is refused with a clear message"
dir="$WORK/variants/in-memory"
mkdir -p "$dir"
variant persistence in-memory > "$dir/membership.yaml"
if (cd "$dir" && $LUNA apply membership.yaml --output "$dir/out") > "$dir/apply.log" 2>&1; then fail "in-memory should be refused"; fi
grep -E "luna-audit" "$dir/apply.log" | sed 's/^/  /' | head -3
grep -q "needs persistence: efcore-postgres or efcore-sqlserver" "$dir/apply.log" || fail "the message should name what is supported"
pass "refused, naming efcore-postgres and efcore-sqlserver"

step "validate explains broken specs"
for bad in bad-misspelt-key.yaml bad-value.yaml; do
  if (cd "$HERE" && $LUNA validate "$bad") > "$WORK/$bad.log" 2>&1; then fail "$bad should not validate"; fi
  sed 's/^/  /' "$WORK/$bad.log" | head -4
done
grep -q "Did you mean 'luna-audit/audited'" "$WORK/bad-misspelt-key.yaml.log" || fail "no did-you-mean for luna-audit/audit"
grep -q "should be one of the entity's field names" "$WORK/bad-value.yaml.log" || fail "no message for the bad field name"
grep -q "'values' should be true or false" "$WORK/bad-value.yaml.log" || fail "no message for the bad values"
pass "both broken specs are refused with a clear message"

printf '\nluna-audit: all checks passed.\n'
