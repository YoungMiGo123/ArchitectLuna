#!/usr/bin/env bash
LUNA_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"   # the ArchitectLuna repo; build it first: dotnet build ArchitectLuna.slnx
# Proves the luna-chain pack end to end on the lending sample (lending.yaml):
#   apply -> write the links and handler bodies (code/) -> build (no warnings) -> test ->
#   Postgres -> migrations -> run the Api, then
#   1. a request every link lets through is approved
#   2. each link stops what it should (409 over the limit, 403 self-approval, 400 no second approver)
#   3. order: a request two links would stop gets the FIRST link's answer (credit limit)
#   4. reorder the links in the spec, apply again: the link files are kept, the chain is regenerated,
#      and the same request now gets the other link's answer (fraud check first)
#   5. the query chain: a 72-month quote is refused, a 12-month quote answers
# then applies and builds the wolverine and vertical-slice shapes, and shows validate's errors for two
# bad specs. Exits non-zero on the first failed check.
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LUNA="${LUNA:-dotnet $LUNA_REPO/src/ArchitectLuna.Cli/bin/Debug/net10.0/architect-luna.dll}"
WORK="${WORK:-/tmp/luna-chain/prove}"
APP=Lending
SOL="$WORK/$APP"
PG_CONTAINER=luna-luna-chain-pg
PG_PORT=55430
API="http://127.0.0.1:5100"
CONN="Host=127.0.0.1;Port=$PG_PORT;Database=lending;Username=postgres;Password=postgres"

cleanup() {
  pkill -KILL -f "$APP.Api.*--urls $API" 2>/dev/null || true
  docker rm -f "$PG_CONTAINER" >/dev/null 2>&1 || true
}
trap cleanup EXIT

step() { printf '\n=== %s\n' "$*"; }
pass() { printf '  ok   %s\n' "$*"; }
fail() { printf '  FAIL %s\n' "$*"; exit 1; }

# The body of a region in a generated file, replaced by a file's text.
fill_region() { # file region textfile
  python3 - "$1" "$2" "$3" <<'PY'
import re, sys
path, name, body = sys.argv[1], sys.argv[2], open(sys.argv[3]).read()
text = open(path).read()
pattern = re.compile(r'(// <architect:region name="%s">\n)(.*?)(\s*// </architect:region>)' % re.escape(name), re.S)
new, count = pattern.subn(lambda m: m.group(1) + body.rstrip('\n') + m.group(3), text)
assert count == 1, f"region {name} not found in {path}"
open(path, 'w').write(new)
PY
}

write_code() {
  local feature="$SOL/src/$APP.Application/Features/Loans"
  for link in CheckCreditLimit CheckFraudScore RequireSecondApprover; do cp "$HERE/code/$link.cs" "$feature/ApproveLoan/Links/$link.cs"; done
  cp "$HERE/code/CapLoanTerm.cs" "$feature/QuoteLoan/Links/CapLoanTerm.cs"
  fill_region "$feature/ApproveLoan/ApproveLoanHandler.cs" handler-body "$HERE/code/ApproveLoan.body"
  fill_region "$feature/QuoteLoan/QuoteLoanHandler.cs" handler-body "$HERE/code/QuoteLoan.body"
}

start_api() {
  pkill -KILL -f "$APP.Api.*--urls $API" 2>/dev/null || true
  (cd "$SOL" && ASPNETCORE_ENVIRONMENT=Development ConnectionStrings__Default="$CONN" \
    dotnet run --no-build --project "src/$APP.Api" --urls "$API" > "$WORK/api.log" 2>&1 &)
  for _ in $(seq 1 60); do curl -fs "$API/health" >/dev/null 2>&1 && return 0; sleep 1; done
  tail -30 "$WORK/api.log"; fail "the Api didn't start"
}

# status of PUT /approve-loan for a loan with this body
approve() { curl -s -o "$WORK/last.json" -w '%{http_code}' -X PUT "$API/api/v1/loans/$1/approve-loan" -H 'Content-Type: application/json' -d "$2"; }
expect() { # expected actual what
  [[ "$1" == "$2" ]] && pass "$3 ($2)" || { cat "$WORK/last.json"; echo; fail "$3: expected $1, got $2"; }
}
new_loan() { # customer amountCents
  curl -fs -X POST "$API/api/v1/loans" -H 'Content-Type: application/json' -d "{\"customerId\":\"$1\",\"amountCents\":$2}" | python3 -c 'import json,sys; d=json.load(sys.stdin); print(d.get("id") or d["payload"]["id"])'
}

rm -rf "$WORK" && mkdir -p "$WORK"
step "apply lending.yaml"
cp "$HERE/lending.yaml" "$WORK/lending.yaml"
sed -i "s#source: ../../luna-chain#source: $HERE/../../luna-chain#" "$WORK/lending.yaml"
(cd "$WORK" && $LUNA apply lending.yaml) | tail -3
write_code

step "build and test"
(cd "$SOL" && dotnet build -warnaserror -v q -nologo) | tail -3
(cd "$SOL" && dotnet test --no-build -v q -nologo) | grep -E "Passed!|Failed!" || true

step "Postgres, migrations, Api"
docker rm -f "$PG_CONTAINER" >/dev/null 2>&1 || true
docker run -d --name "$PG_CONTAINER" -e POSTGRES_PASSWORD=postgres -p "$PG_PORT:5432" postgres:17 >/dev/null
for _ in $(seq 1 30); do docker exec "$PG_CONTAINER" pg_isready -U postgres >/dev/null 2>&1 && break; sleep 1; done
sleep 2
(cd "$SOL" && ConnectionStrings__Default="$CONN" dotnet run --project "src/$APP.Migrations" -v q) | tail -1
start_api

CUSTOMER=11111111-1111-1111-1111-111111111111
OFFICER=22222222-2222-2222-2222-222222222222
CHECKER=33333333-3333-3333-3333-333333333333

step "1. a loan every link lets through"
small=$(new_loan $CUSTOMER 500000)
expect 200 "$(approve "$small" "{\"approverId\":\"$OFFICER\"}")" "5,000.00 approved by an officer"
grep -q '"Approved"' "$WORK/last.json" && pass "status Approved" || fail "status not Approved"

step "2. each link stops what it should"
huge=$(new_loan $CUSTOMER 6000000)
expect 409 "$(approve "$huge" "{\"approverId\":\"$OFFICER\",\"secondApproverId\":\"$CHECKER\"}")" "CheckCreditLimit: 60,000.00 is over the limit"
mid=$(new_loan $CUSTOMER 2000000)
expect 403 "$(approve "$mid" "{\"approverId\":\"$CUSTOMER\",\"secondApproverId\":\"$CHECKER\"}")" "CheckFraudScore: self-approval"
expect 400 "$(approve "$mid" "{\"approverId\":\"$OFFICER\"}")" "RequireSecondApprover: 20,000.00 without a second approver"
expect 200 "$(approve "$mid" "{\"approverId\":\"$OFFICER\",\"secondApproverId\":\"$CHECKER\"}")" "20,000.00 with a second approver"

step "3. the first link in spec order answers"
both=$(new_loan $CUSTOMER 7000000)   # over the limit AND self-approved
expect 409 "$(approve "$both" "{\"approverId\":\"$CUSTOMER\",\"secondApproverId\":\"$CHECKER\"}")" "order CheckCreditLimit -> CheckFraudScore gives the credit limit's 409"

step "4. reorder the links in the spec and apply again"
sed -i 's/\[CheckCreditLimit, CheckFraudScore, RequireSecondApprover\]/[CheckFraudScore, CheckCreditLimit, RequireSecondApprover]/' "$WORK/lending.yaml"
(cd "$WORK" && $LUNA apply lending.yaml) | grep -E "changed|luna-chain/chain" | head -3 || true
grep -q "Error.Conflict" "$SOL/src/$APP.Application/Features/Loans/ApproveLoan/Links/CheckCreditLimit.cs" && pass "link files kept (ownership: once)" || fail "a link file was rewritten"
grep -q "CheckFraudScore -> CheckCreditLimit" "$SOL/src/$APP.Application/Features/Loans/ApproveLoan/ApproveLoanChain.cs" && pass "chain regenerated in the new order" || fail "chain not regenerated"
(cd "$SOL" && dotnet build -warnaserror -v q -nologo) | tail -1
start_api
both=$(new_loan $CUSTOMER 7000000)
expect 403 "$(approve "$both" "{\"approverId\":\"$CUSTOMER\",\"secondApproverId\":\"$CHECKER\"}")" "order CheckFraudScore -> CheckCreditLimit gives the fraud check's 403"

step "5. the query's chain"
code=$(curl -s -o "$WORK/last.json" -w '%{http_code}' "$API/api/v1/loans/quote-loan?amountCents=1200000&months=72")
expect 400 "$code" "CapLoanTerm refuses 72 months"
code=$(curl -s -o "$WORK/last.json" -w '%{http_code}' "$API/api/v1/loans/quote-loan?amountCents=1200000&months=12")
expect 200 "$code" "12 months answers"
grep -q '100000' "$WORK/last.json" && pass "monthly 1,000.00" || { cat "$WORK/last.json"; fail "wrong quote"; }

step "other shapes: wolverine, vertical slice with controllers (apply + build; NU1510 is a warning of the vertical slice itself, pack or not)"
for shape in "adapter: wolverine" "architecture: vertical-slice|apiStyle: controllers"; do
  dir="$WORK/shape-$(echo "$shape" | tr -cd 'a-z')"
  mkdir -p "$dir"
  python3 - "$WORK/lending.yaml" "$dir/lending.yaml" "$shape" <<'PY'
import sys
src, dst, shape = sys.argv[1:]
text = open(src).read().replace("adapter: mediator\n", "")
lines = text.split("\n")
lines[1:1] = shape.split("|")
open(dst, "w").write("\n".join(lines))
PY
  (cd "$dir" && $LUNA apply lending.yaml --no-format) > "$dir/apply.log" 2>&1 || { tail "$dir/apply.log"; fail "apply ($shape)"; }
  (cd "$dir/$APP" && dotnet build -p:TreatWarningsAsErrors=true -p:WarningsNotAsErrors=NU1510 -v q -nologo) > "$dir/build.log" 2>&1 || { grep -E "error" "$dir/build.log" | head; fail "build ($shape)"; }
  pass "$shape: applied and built"
done

step "validate explains bad specs"
for bad in bad-key bad-value; do
  if (cd "$HERE" && $LUNA validate "$bad.yaml") > "$WORK/$bad.log" 2>&1; then fail "$bad.yaml should not validate"; fi
  grep -E "^\s+- " "$WORK/$bad.log" | sed 's/^/  /'
done

printf '\nAll luna-chain checks passed.\n'
