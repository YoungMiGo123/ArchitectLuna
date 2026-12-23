#!/usr/bin/env bash
LUNA_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"   # the ArchitectLuna repo; build it first: dotnet build ArchitectLuna.slnx
# Proves the luna-saga pack end to end on the shop sample (shop.yaml):
#   apply -> write the hand-written code (code/) -> apply again -> build (no warnings) -> test ->
#   Postgres -> migrations -> run the Api, then
#   1. happy path, run in the request: all four steps complete (ChargePayment retried once)
#   2. a step fails for good: the finished steps are undone in reverse order -> Compensated
#   3. a saga past its timeout, run by the background service: cut off and undone -> TimedOut
#   4. a crash mid-saga (kill -9 while a step waits): after a restart the background service
#      resumes from the saved step, without running the finished steps again -> Completed
# then applies and builds the other shapes (wolverine, vertical slice, controllers, SQL Server),
# runs the wolverine shape too (happy path, failing step, timeout),
# and shows that validate explains two bad specs. Exits non-zero on the first failed check.
# Usage: prove.sh [--skip-variants]
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PACK="$(cd "$HERE/../../luna-saga" && pwd)"
LUNA="${LUNA:-dotnet $LUNA_REPO/src/ArchitectLuna.Cli/bin/Debug/net10.0/architect-luna.dll}"
WORK="${WORK:-/tmp/luna-saga/prove}"
APP=Shop
SOL="$WORK/$APP"
PG_CONTAINER=luna-luna-saga-pg
PG_PORT=55431
API_PORT=5101
API="http://127.0.0.1:$API_PORT"
CONN="Host=127.0.0.1;Port=$PG_PORT;Database=shop;Username=postgres;Password=postgres"
HOLDS="$WORK/carrier-holds"
CUSTOMER=7a0e6b1e-4a7c-4c39-9a45-1f6f0f2b9c11
SKIP_VARIANTS=false
[[ "${1:-}" == "--skip-variants" ]] && SKIP_VARIANTS=true

cleanup() {
  pkill -KILL -f "$APP.Api.*--urls $API" 2>/dev/null || true
  docker rm -f "$PG_CONTAINER" >/dev/null 2>&1 || true
}
trap cleanup EXIT

step() { printf '\n=== %s\n' "$*"; }
pass() { printf '  ok   %s\n' "$*"; }
fail() { printf '  FAIL %s\n' "$*" >&2; exit 1; }
expect() { # expect <description> <actual> <expected>
  if [[ "$2" == "$3" ]]; then pass "$1: $2"; else fail "$1: got '$2', expected '$3'"; fi
}
sql() { docker exec "$PG_CONTAINER" psql -U postgres -d "$(sed -E 's/.*Database=([^;]*).*/\1/' <<<"$CONN")" -tAc "$1"; }
wait_for() { # wait_for <description> <seconds> <command...>
  local what="$1" seconds="$2"; shift 2
  for ((i = 0; i < seconds * 4; i++)); do
    if "$@" >/dev/null 2>&1; then pass "$what"; return 0; fi
    sleep 0.25
  done
  fail "$what (waited ${seconds}s)"
}

start_api() { # runs the Api in the background, logging to $WORK/api-<name>.log
  (cd "$SOL" && env ASPNETCORE_ENVIRONMENT=Development \
      ConnectionStrings__Default="$CONN" \
      Sagas__PollInterval=00:00:01 \
      Sagas__LeaseDuration=00:00:03 \
      Sagas__RetryDelay=00:00:00.200 \
      SHOP_CARRIER_HOLD_DIR="$HOLDS" \
      dotnet run --no-build --no-launch-profile --project "src/$APP.Api" --urls "$API" \
      >"$WORK/api-$1.log" 2>&1) &
  wait_for "Api ($1) is ready on :$API_PORT" 60 curl -fs "$API/health/ready"
}
kill_api() { # kill_api <signal>: stops the app process itself (not just 'dotnet run') and waits until it has exited
  pkill "-$1" -f "$APP.Api.*--urls $API" || true
  for ((i = 0; i < 160; i++)); do pgrep -f "$APP.Api.*--urls $API" >/dev/null || return 0; sleep 0.25; done
  fail "the Api didn't stop"
}

# place_order <sku> <quantity> <amount cents> <ship to> <carrier> <wait true|false> [ship within seconds]
# prints the saga id; the response is in $WORK/last.json
place_order() {
  local within="${7:-null}"
  local code
  code=$(curl -s -o "$WORK/last.json" -w '%{http_code}' -X POST "$API/api/v1/orders/place-order" -H 'Content-Type: application/json' \
    -d "{\"customerId\":\"$CUSTOMER\",\"sku\":\"$1\",\"quantity\":$2,\"amountCents\":$3,\"shipTo\":\"$4\",\"carrier\":\"$5\",\"waitForFulfilment\":$6,\"shipWithinSeconds\":$within}")
  [[ "$code" == 200 ]] || fail "place-order answered $code: $(cat "$WORK/last.json")"
  jq -r '.payload.sagaId' "$WORK/last.json"
}
saga() { curl -fs "$API/api/v1/sagas/$1" > "$WORK/saga.json" && jq -r "$2" "$WORK/saga.json"; }
saga_finished() { [[ "$(saga "$1" '.payload.status')" =~ ^(Completed|Compensated|Failed|TimedOut)$ ]]; }
history() { # history <saga id>: "Action Step#attempt" per line
  saga "$1" '.payload.history[] | "\(.action) \(.step)#\(.attempt)"'
}
available() { sql "SELECT \"Available\" FROM \"Products\" WHERE \"Sku\" = '$1'"; }

# ----------------------------------------------------------------------------------------------
step "Apply shop.yaml into $WORK"
docker rm -f "$PG_CONTAINER" >/dev/null 2>&1 || true
rm -rf "$WORK" && mkdir -p "$WORK/spec" "$HOLDS"
sed "s#source: ../../luna-saga#source: $PACK#" "$HERE/shop.yaml" > "$WORK/spec/shop.yaml"
$LUNA apply "$WORK/spec/shop.yaml" --output "$WORK" > "$WORK/apply.log" 2>&1 || { cat "$WORK/apply.log"; fail "apply"; }
grep -q "luna-saga is new" "$WORK/apply.log" && pass "apply used the pack"
for f in Common/Sagas/SagaStatus.cs Common/Sagas/SagaStep.cs Common/Sagas/SagaDefinition.cs Common/Sagas/ISagaRunner.cs \
         Features/Orders/Sagas/OrderFulfilment/OrderFulfilmentSagaDefinition.cs Features/Orders/Sagas/OrderFulfilment/Steps/BookShipment.cs; do
  [[ -f "$SOL/src/$APP.Application/$f" ]] || fail "missing $f"
done
for f in SagaState.cs SagaStateConfiguration.cs SagaRunner.cs SagaWorker.cs SagaOptions.cs; do
  [[ -f "$SOL/src/$APP.Infrastructure/Sagas/$f" ]] || fail "missing Infrastructure/Sagas/$f"
done
grep -q '"Sagas"' "$SOL"/src/$APP.Migrations/Migrations/*_Initial.cs && pass "the Initial migration creates the Sagas table"

step "Write the hand-written code (steps and the PlaceOrder handler body)"
write_code() { # write_code <solution folder> <mediator|wolverine>: the steps, the usings and the handler body
  local steps="$1/src/$APP.Application/Features/Orders/Sagas/OrderFulfilment/Steps"
  for s in ReserveStock ChargePayment BookShipment MarkOrderFulfilled; do cp "$HERE/code/$s.cs" "$steps/$s.cs"; done
  cp "$HERE/code/OrdersUsings.cs" "$1/src/$APP.Application/Features/Orders/OrdersUsings.cs"
  python3 - "$1/src/$APP.Application/Features/Orders/PlaceOrder/PlaceOrderHandler.cs" "$HERE/code/PlaceOrder.handler-body.cs" "$2" <<'PY'
import sys
path, body, adapter = sys.argv[1], open(sys.argv[2]).read(), sys.argv[3]
if adapter == "wolverine":  # Wolverine handlers get their services as Handle parameters, not _fields
    body = body.replace("_dbContextFactory", "dbContextFactory").replace("_orderFulfilmentSaga", "orderFulfilmentSaga")
text = open(path).read()
start = '// <architect:region name="handler-body">\n'
i = text.index(start) + len(start)
j = text.index('        // </architect:region>', i)
open(path, 'w').write(text[:i] + body + text[j:])
PY
}
STEPS="$SOL/src/$APP.Application/Features/Orders/Sagas/OrderFulfilment/Steps"
write_code "$SOL" mediator
pass "4 steps and the handler body written"

step "Apply again: the steps (written once) and the handler body are kept"
$LUNA apply "$WORK/spec/shop.yaml" --output "$WORK" > "$WORK/apply2.log" 2>&1 || { cat "$WORK/apply2.log"; fail "second apply"; }
cmp -s "$HERE/code/ChargePayment.cs" "$STEPS/ChargePayment.cs" && pass "ChargePayment.cs untouched"
grep -q "_orderFulfilmentSaga.RunAsync(data, options" "$SOL/src/$APP.Application/Features/Orders/PlaceOrder/PlaceOrderHandler.cs" && pass "handler body kept"

step "Build (no warnings) and test"
(cd "$SOL" && dotnet build > "$WORK/build.log" 2>&1) || { grep -E "error" "$WORK/build.log" | head -30; fail "build"; }
grep -qE "^\s+0 Warning\(s\)" "$WORK/build.log" && pass "build: 0 warnings, 0 errors" || { grep -E "warning" "$WORK/build.log" | sort -u | head; fail "build has warnings"; }
(cd "$SOL" && dotnet test --no-build > "$WORK/test.log" 2>&1) || { tail -30 "$WORK/test.log"; fail "dotnet test"; }
pass "dotnet test: $(grep -E 'Passed!|total:' "$WORK/test.log" | tr -s ' ' | paste -sd ';' -)"

step "Postgres in Docker ($PG_CONTAINER on :$PG_PORT) and migrations"
docker run -d --name "$PG_CONTAINER" -e POSTGRES_PASSWORD=postgres -p "$PG_PORT:5432" postgres:17 >/dev/null
wait_for "Postgres is up" 60 docker exec "$PG_CONTAINER" pg_isready -U postgres
sleep 1
(cd "$SOL" && ConnectionStrings__Default="$CONN" dotnet run --no-build --project "src/$APP.Migrations" > "$WORK/migrations.log" 2>&1) || { tail -20 "$WORK/migrations.log"; fail "migrations"; }
expect "Sagas table columns" "$(sql "SELECT string_agg(column_name, ',' ORDER BY ordinal_position) FROM information_schema.columns WHERE table_name = 'Sagas'")" \
  "Id,SagaType,Status,CurrentStep,CurrentStepName,Data,History,LastError,CreatedAt,UpdatedAt,CompletedAt,TimeoutAt,TimedOutAt,LeaseOwner,LeaseExpiresAt,Version"

start_api first
code=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$API/api/v1/catalog" -H 'Content-Type: application/json' -d '{"sku":"LAMP-1","name":"Desk lamp","available":10}')
expect "create product LAMP-1 (10 in stock)" "$code" 201

# ----------------------------------------------------------------------------------------------
step "1. Happy path, run in the request (amount ends in 13 cents: the gateway times out once)"
S1=$(place_order LAMP-1 2 2513 NL dhl true)
expect "PlaceOrder answers" "$(jq -r '.payload.sagaStatus' "$WORK/last.json")" Completed
expect "GET /api/v1/sagas/{id} status" "$(saga "$S1" '.payload.status')" Completed
expect "history" "$(history "$S1" | paste -sd ' ' -)" \
  "Started #0 StepStarted ReserveStock#1 StepCompleted ReserveStock#1 StepStarted ChargePayment#1 StepFailed ChargePayment#1 StepStarted ChargePayment#2 StepCompleted ChargePayment#2 StepStarted BookShipment#1 StepCompleted BookShipment#1 StepStarted MarkOrderFulfilled#1 StepCompleted MarkOrderFulfilled#1 Completed #0"
expect "the retried failure says why" "$(saga "$S1" '.payload.history[4].detail')" "HttpRequestException: The payment gateway timed out."
expect "data handed on by the steps (paymentId set, notes)" "$(saga "$S1" '(.payload.data.paymentId != null), .payload.data.notes[1]' | paste -sd ' ' -)" "true charged 2513 cents on attempt 2"
expect "row in Sagas" "$(sql "SELECT \"Status\" || ' step ' || \"CurrentStep\" || ' lease ' || coalesce(\"LeaseOwner\", 'none') || ' saved ' || (\"Version\" > 8) FROM \"Sagas\" WHERE \"Id\" = '$S1'")" "Completed step 4 lease none saved true"
expect "order" "$(sql "SELECT \"Status\" FROM \"Orders\" WHERE \"Id\" = '$S1'")" Fulfilled
expect "payment" "$(sql "SELECT count(*) || ' ' || max(\"Status\") FROM \"Payments\" WHERE \"OrderId\" = '$S1'")" "1 Captured"
expect "shipment" "$(sql "SELECT count(*) || ' ' || max(\"Status\") FROM \"Shipments\" WHERE \"OrderId\" = '$S1'")" "1 Booked"
expect "stock" "$(available LAMP-1)" 8

step "2. A step fails for good (nobody ships to ZZ): compensations in reverse order"
S2=$(place_order LAMP-1 3 4000 ZZ dhl true)
expect "PlaceOrder answers" "$(jq -r '.payload.sagaStatus' "$WORK/last.json")" Compensated
expect "history" "$(history "$S2" | paste -sd ' ' -)" \
  "Started #0 StepStarted ReserveStock#1 StepCompleted ReserveStock#1 StepStarted ChargePayment#1 StepCompleted ChargePayment#1 StepStarted BookShipment#1 StepFailed BookShipment#1 CompensationStarted RefundPayment#1 CompensationCompleted RefundPayment#1 CompensationStarted ReleaseStock#1 CompensationCompleted ReleaseStock#1 Compensated #0"
expect "lastError" "$(saga "$S2" '.payload.lastError')" "BookShipment failed: No carrier ships to ZZ."
expect "row in Sagas" "$(sql "SELECT \"Status\" || ' step ' || \"CurrentStep\" FROM \"Sagas\" WHERE \"Id\" = '$S2'")" "Compensated step -1"
expect "payment refunded" "$(sql "SELECT \"Status\" FROM \"Payments\" WHERE \"OrderId\" = '$S2'")" Refunded
expect "reservation released" "$(sql "SELECT \"Released\" FROM \"StockReservations\" WHERE \"OrderId\" = '$S2'")" t
expect "no shipment" "$(sql "SELECT count(*) FROM \"Shipments\" WHERE \"OrderId\" = '$S2'")" 0
expect "order cancelled" "$(sql "SELECT \"Status\" FROM \"Orders\" WHERE \"Id\" = '$S2'")" Cancelled
expect "stock given back" "$(available LAMP-1)" 8

step "3. Timeout: a 4-second order handed to the background service; the carrier never confirms"
S3=$(place_order LAMP-1 1 1500 NL manual false 4)
expect "PlaceOrder answers at once" "$(jq -r '.payload.sagaStatus' "$WORK/last.json")" Running
wait_for "the background service finishes it" 30 saga_finished "$S3"
expect "status" "$(saga "$S3" '.payload.status')" TimedOut
expect "history" "$(history "$S3" | paste -sd ' ' -)" \
  "Started #0 StepStarted ReserveStock#1 StepCompleted ReserveStock#1 StepStarted ChargePayment#1 StepCompleted ChargePayment#1 StepStarted BookShipment#1 StepFailed BookShipment#1 TimedOut #0 CompensationStarted RefundPayment#1 CompensationCompleted RefundPayment#1 CompensationStarted ReleaseStock#1 CompensationCompleted ReleaseStock#1 Compensated #0"
expect "started for the background service" "$(saga "$S3" '.payload.history[0].detail')" "handed to the background service"
expect "the cut-off step" "$(saga "$S3" '.payload.history[6].detail')" "cut off: the saga timed out"
expect "row in Sagas" "$(sql "SELECT \"Status\" || ' timedOutAt set: ' || (\"TimedOutAt\" IS NOT NULL) FROM \"Sagas\" WHERE \"Id\" = '$S3'")" "TimedOut timedOutAt set: true"
expect "payment refunded, reservation released, order cancelled" \
  "$(sql "SELECT p.\"Status\" || ' ' || r.\"Released\" || ' ' || o.\"Status\" FROM \"Orders\" o JOIN \"Payments\" p ON p.\"OrderId\" = o.\"Id\" JOIN \"StockReservations\" r ON r.\"OrderId\" = o.\"Id\" WHERE o.\"Id\" = '$S3'")" "Refunded true Cancelled"
expect "stock given back" "$(available LAMP-1)" 8

step "4. Crash mid-saga: kill -9 while BookShipment waits, confirm, restart, resume"
S4=$(place_order LAMP-1 2 3000 NL manual false)
wait_for "BookShipment is running" 20 bash -c "[[ \$(curl -fs $API/api/v1/sagas/$S4 | jq -r '.payload.history[-1] | \"\(.action) \(.step)\"') == 'StepStarted BookShipment' ]]"
expect "saved before the crash" "$(sql "SELECT \"Status\" || ' step ' || \"CurrentStep\" || ' ' || \"CurrentStepName\" || ' leased ' || (\"LeaseOwner\" IS NOT NULL) FROM \"Sagas\" WHERE \"Id\" = '$S4'")" "Running step 2 BookShipment leased true"
kill_api KILL
pass "Api killed (SIGKILL) mid-step"
touch "$HOLDS/$S4.confirmed"
start_api after-crash
wait_for "the background service resumes and finishes it" 45 saga_finished "$S4"
expect "status" "$(saga "$S4" '.payload.status')" Completed
expect "history" "$(history "$S4" | paste -sd ' ' -)" \
  "Started #0 StepStarted ReserveStock#1 StepCompleted ReserveStock#1 StepStarted ChargePayment#1 StepCompleted ChargePayment#1 StepStarted BookShipment#1 Resumed BookShipment#0 StepStarted BookShipment#1 StepCompleted BookShipment#1 StepStarted MarkOrderFulfilled#1 StepCompleted MarkOrderFulfilled#1 Completed #0"
expect "ReserveStock and ChargePayment ran once" "$(saga "$S4" '[.payload.history[] | select(.action == "StepStarted" and (.step == "ReserveStock" or .step == "ChargePayment"))] | length')" 2
expect "one reservation, one payment, one shipment" "$(sql "SELECT (SELECT count(*) FROM \"StockReservations\" WHERE \"OrderId\" = '$S4') || ' ' || (SELECT count(*) FROM \"Payments\" WHERE \"OrderId\" = '$S4') || ' ' || (SELECT count(*) FROM \"Shipments\" WHERE \"OrderId\" = '$S4')")" "1 1 1"
expect "stock taken once" "$(available LAMP-1)" 6
expect "order" "$(sql "SELECT \"Status\" FROM \"Orders\" WHERE \"Id\" = '$S4'")" Fulfilled
grep -q "Saga OrderFulfilment $S4 resumed" "$WORK/api-after-crash.log" && pass "the log says it was resumed"

step "Graceful stop: a saga mid-step gives up its lease and is resumed at once"
S5=$(place_order LAMP-1 1 1200 NL manual false)
wait_for "BookShipment is running" 20 bash -c "[[ \$(curl -fs $API/api/v1/sagas/$S5 | jq -r '.payload.history[-1].step') == 'BookShipment' ]]"
kill_api TERM
expect "interrupted, lease given up" "$(sql "SELECT \"Status\" || ' ' || (\"LeaseExpiresAt\" <= now()) FROM \"Sagas\" WHERE \"Id\" = '$S5'")" "Running true"
touch "$HOLDS/$S5.confirmed"
start_api after-stop
wait_for "resumed and finished" 20 saga_finished "$S5"
expect "status" "$(saga "$S5" '.payload.status')" Completed
expect "history has Interrupted then Resumed" "$(history "$S5" | grep -E '^(Interrupted|Resumed)' | paste -sd ' ' -)" "Interrupted BookShipment#0 Resumed BookShipment#0"

expect "GET an unknown saga" "$(curl -s -o /dev/null -w '%{http_code}' "$API/api/v1/sagas/00000000-0000-0000-0000-000000000001")" 404
kill_api TERM

# ----------------------------------------------------------------------------------------------
if [[ "$SKIP_VARIANTS" == false ]]; then
  warnings() { grep -oE "warning [A-Z]+[0-9]+: .*" "$1" | sed 's/ \[.*//' | sort -u; }
  variant() { # variant <name> <sed expression for the spec>: apply + build with the pack, and the same shape without it
    local dir="$WORK/variants/$1"
    mkdir -p "$dir/with" "$dir/without"
    sed -e "s#source: ../../luna-saga#source: $PACK#" -e "$2" "$HERE/shop.yaml" > "$dir/with/shop.yaml"
    # The same spec without the pack: no packs, no luna-saga keys.
    sed -e '/^packs:/,/^$/d' -e '/luna-saga\/starts/d' -e '/luna-saga\/sagas:/,$d' -e "$2" "$HERE/shop.yaml" > "$dir/without/shop.yaml"
    for side in with without; do
      $LUNA apply "$dir/$side/shop.yaml" --no-format > "$dir/$side/apply.log" 2>&1 || { tail -20 "$dir/$side/apply.log"; fail "$1 ($side the pack): apply"; }
      (cd "$dir/$side/$APP" && dotnet build > "$dir/$side/build.log" 2>&1) || { grep -E " error " "$dir/$side/build.log" | sort -u | head -20; fail "$1 ($side the pack): build"; }
    done
    local added
    added=$(comm -23 <(warnings "$dir/with/build.log") <(warnings "$dir/without/build.log"))
    [[ -z "$added" ]] || { echo "$added"; fail "$1: the pack adds warnings"; }
    pass "$1: apply + build; warnings: $(warnings "$dir/with/build.log" | wc -l | tr -d ' ') unique, none added by the pack"
  }
  step "Other shapes: apply + build"
  variant wolverine 's/^adapter: mediator/adapter: wolverine/'

  step "Wolverine at runtime: the same code, its own database"
  SOL="$WORK/variants/wolverine/with/$APP"
  CONN="Host=127.0.0.1;Port=$PG_PORT;Database=shop_wolverine;Username=postgres;Password=postgres"
  write_code "$SOL" wolverine
  (cd "$SOL" && dotnet build > "$WORK/variants/wolverine/runtime-build.log" 2>&1) || { grep -E " error " "$WORK/variants/wolverine/runtime-build.log" | sort -u | head; fail "wolverine: build with the code"; }
  # The wolverine shape's Migrations can't create a database (an Npgsql version clash between
  # WolverineFx.Postgresql and the EF Core provider, without the pack too), so create it first.
  docker exec "$PG_CONTAINER" psql -U postgres -c "CREATE DATABASE shop_wolverine" >/dev/null
  (cd "$SOL" && ConnectionStrings__Default="$CONN" dotnet run --no-build --project "src/$APP.Migrations" > "$WORK/variants/wolverine/migrations.log" 2>&1) || { tail -20 "$WORK/variants/wolverine/migrations.log"; fail "wolverine: migrations"; }
  start_api wolverine
  curl -fs -o /dev/null -X POST "$API/api/v1/catalog" -H 'Content-Type: application/json' -d '{"sku":"LAMP-1","name":"Desk lamp","available":10}' || fail "wolverine: create product"
  W1=$(place_order LAMP-1 2 2513 NL dhl true)
  expect "wolverine happy path" "$(saga "$W1" '.payload.status')" Completed
  W2=$(place_order LAMP-1 1 4000 ZZ dhl true)
  expect "wolverine failing step" "$(saga "$W2" '.payload.status') $(saga "$W2" '[.payload.history[] | select(.action == "CompensationCompleted") | .step] | join(",")')" "Compensated RefundPayment,ReleaseStock"
  W3=$(place_order LAMP-1 1 1500 NL manual false 3)
  wait_for "wolverine: the background service times it out" 30 saga_finished "$W3"
  expect "wolverine timeout" "$(saga "$W3" '.payload.status')" TimedOut
  expect "wolverine stock (2 taken, the rest given back)" "$(available LAMP-1)" 8
  kill_api TERM
  variant vertical-slice 's/^adapter: mediator/adapter: mediator\narchitecture: vertical-slice/'
  variant wolverine-vertical-slice-controllers 's/^adapter: mediator/adapter: wolverine\narchitecture: vertical-slice\napiStyle: controllers/'
  variant sqlserver 's/^persistence: efcore-postgres/persistence: efcore-sqlserver/'
  grep -q "class SagasController" "$WORK/variants/wolverine-vertical-slice-controllers/with/$APP/src/$APP.Api/Sagas/SagasController.cs" && pass "controllers: SagasController"
  grep -q "Sagas" "$WORK/variants/sqlserver/with/$APP"/src/$APP.Migrations/Migrations/*_Initial.cs && pass "sqlserver: migration creates Sagas"

  step "Persistence without a database is refused"
  mkdir -p "$WORK/variants/none"
  sed -e "s#source: ../../luna-saga#source: $PACK#" -e 's/^persistence: efcore-postgres/persistence: none/' "$HERE/shop.yaml" > "$WORK/variants/none/shop.yaml"
  if $LUNA apply "$WORK/variants/none/shop.yaml" --no-format > "$WORK/variants/none/apply.log" 2>&1; then fail "persistence none was accepted"; fi
  grep -q "set persistence to efcore-postgres or efcore-sqlserver" "$WORK/variants/none/apply.log" && pass "persistence none: $(grep -o "luna-saga keeps.*" "$WORK/variants/none/apply.log" | head -1)"
fi

step "validate explains bad specs"
for bad in bad-key bad-value; do
  sed "s#source: ../../luna-saga#source: $PACK#" "$HERE/$bad.yaml" > "$WORK/spec/$bad.yaml"
  if $LUNA validate "$WORK/spec/$bad.yaml" > "$WORK/$bad.log" 2>&1; then fail "$bad.yaml passed validate"; fi
  grep -q "Exception" "$WORK/$bad.log" && fail "$bad.yaml crashed validate"
  pass "$bad.yaml is refused:"
  grep -E '^\s+- ' "$WORK/$bad.log" | sed 's/^/      /'
done

printf '\nAll luna-saga checks passed.\n'
