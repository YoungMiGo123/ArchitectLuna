#!/usr/bin/env bash
LUNA_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"   # the ArchitectLuna repo; build it first: dotnet build ArchitectLuna.slnx
# Proves the luna-resilience pack end to end: applies storefront.yaml, writes the three handlers,
# builds and tests the solution, runs it on PostgreSQL against a stub of the payments and shipping
# services (stub.py), and shows with curl that retries, timeouts and the circuit breaker work. Then
# applies and builds the spec with Wolverine and with vertical slice, and checks that validate
# explains two broken specs. Exits non-zero on any failure.
#
#   ./prove.sh                      (LUNA="architect-luna" to use an installed CLI)
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
LUNA="${LUNA:-dotnet $LUNA_REPO/src/ArchitectLuna.Cli/bin/Debug/net10.0/architect-luna.dll}"
WORK=/tmp/luna-resilience/prove
APP=Storefront
SOL="$WORK/$APP"
PG=luna-luna-resilience-pg
PG_PORT=55434
API_PORT=5104
STUB_PORT=59105  # out of the 51xx range other samples use for their Apis
API="http://127.0.0.1:$API_PORT"
STUB="http://127.0.0.1:$STUB_PORT"
CONN="Host=127.0.0.1;Port=$PG_PORT;Database=storefront;Username=postgres;Password=postgres"
API_PID=""
STUB_PID=""

step() { printf '\n== %s\n' "$*"; }
fail() { printf 'FAIL: %s\n' "$*" >&2; exit 1; }
pass() { printf '  ok: %s\n' "$*"; }

cleanup() {
  [[ -n "$API_PID" ]] && kill "$API_PID" 2>/dev/null || true
  [[ -n "$STUB_PID" ]] && kill "$STUB_PID" 2>/dev/null || true
  docker rm -f "$PG" >/dev/null 2>&1 || true
}
trap cleanup EXIT

# call METHOD PATH [JSON]: sets STATUS, SECONDS_TAKEN and BODY (and RETRY_AFTER).
call() {
  local method=$1 path=$2 data=${3:-}
  local args=(-s -o "$WORK/body.json" -D "$WORK/headers.txt" -w '%{http_code} %{time_total}\n' -X "$method" "$API$path")
  [[ -n "$data" ]] && args+=(-H 'Content-Type: application/json' --data "$data")
  read -r STATUS SECONDS_TAKEN < <(curl "${args[@]}")
  BODY="$(cat "$WORK/body.json")"
  RETRY_AFTER="$(grep -i '^retry-after:' "$WORK/headers.txt" | tr -d '\r' | awk '{print $2}' || true)"
  printf '  %s %s -> %s in %ss %s\n' "$method" "$path" "$STATUS" "$SECONDS_TAKEN" "$(echo "$BODY" | head -c 200)"
}
stub() { curl -sf -X POST "$STUB/__control" -H 'Content-Type: application/json' --data "$1" >/dev/null; }
stub_reset() { curl -sf -X POST "$STUB/__reset" >/dev/null; }
# stub_count METHOD PREFIX: how many calls the stub has received for that method and path prefix.
stub_count() { curl -sf "$STUB/__log" | python3 -c "import json,sys; print(sum(1 for c in json.load(sys.stdin) if c['method']=='$1' and c['path'].startswith('$2')))"; }
lt() { python3 -c "import sys; sys.exit(0 if float('$1') < float('$2') else 1)"; }
# json KEY...: a value of the last response body, e.g. json payload id.
json() { echo "$BODY" | python3 -c "import json,sys; d=json.load(sys.stdin)
for k in sys.argv[1:]: d=d[k]
print(d)" "$@"; }

# write_region FILE REGION: replaces a protected region's body with stdin.
write_region() {
  cat > "$WORK/region.txt"
  python3 - "$1" "$2" "$WORK/region.txt" <<'PY'
import re, sys
path, region, source = sys.argv[1:]
body = open(source).read()
text = open(path).read()
pattern = re.compile(r'(// <architect:region name="%s">\n)(.*?)(\s*// </architect:region>)' % re.escape(region), re.S)
if not pattern.search(text):
    sys.exit(f"no region {region} in {path}")
text = pattern.sub(lambda m: m.group(1) + body.rstrip("\n") + m.group(3), text, count=1)
open(path, "w").write(text)
PY
}

step "apply $HERE/storefront.yaml"
rm -rf "$WORK" && mkdir -p "$WORK"
(cd "$HERE" && $LUNA apply storefront.yaml --output "$WORK") | tail -5
F="$SOL/src/$APP.Application/Features/Orders"
for f in \
  src/$APP.Application/Common/Clients/DownstreamException.cs \
  src/$APP.Application/Common/Clients/Payments/IPaymentsClient.cs \
  src/$APP.Application/Common/Clients/Payments/IPaymentsClient.Methods.cs \
  src/$APP.Application/Common/Clients/Payments/PaymentsContracts.cs \
  src/$APP.Infrastructure/Clients/Payments/PaymentsClient.cs \
  src/$APP.Infrastructure/Clients/Payments/PaymentsClient.Methods.cs \
  src/$APP.Infrastructure/Clients/Shipping/ShippingClient.cs \
  src/$APP.Infrastructure/Clients/DownstreamResponse.cs \
  src/$APP.Api/Common/Resilience/ResilientClientRegistration.cs \
  src/$APP.Api/Common/Resilience/Clients/PaymentsClientSetup.cs \
  src/$APP.Api/Common/Resilience/DownstreamExceptionHandler.cs \
  src/$APP.Api/PackRegistrations.cs; do
  [[ -f "$SOL/$f" ]] || fail "apply did not write $f"
done
pass "the pack's files are there"
grep -q 'IPaymentsClient paymentsClient' "$F/PayOrder/PayOrderHandler.cs" || fail "PayOrderHandler did not get IPaymentsClient"
grep -q 'IShippingClient shippingClient' "$F/QuoteDelivery/QuoteDeliveryHandler.cs" || fail "QuoteDeliveryHandler did not get IShippingClient"
grep -q 'IPaymentsClient' "$F/QuoteDelivery/QuoteDeliveryHandler.cs" && fail "QuoteDeliveryHandler got a client it does not use"
pass "handlers that use a client get it injected, and only those"

step "write the three handler bodies"
write_region "$F/PayOrder/PayOrderHandler.cs" handler-body <<'CS'
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var order = await dbContext.Orders.FindAsync(new object[] { message.Id }, cancellationToken);
        if (order is null)
        {
            return Result<PayOrderResult>.Failure(Error.NotFound($"Order '{message.Id}' was not found."));
        }

        if (order.Status == OrderStatus.Paid)
        {
            return Result<PayOrderResult>.Failure(Error.Conflict($"Order '{message.Id}' is already paid."));
        }

        // A failure the client's pipeline can't recover from throws DownstreamException: 502/503/504.
        var charge = await _paymentsClient.CreateChargeAsync(
            new global::Storefront.Application.Common.Clients.Payments.CreateChargeRequest(order.Id, order.AmountCents, "ZAR"),
            cancellationToken);
        order.ChargeId = charge.ChargeId;
        order.Status = OrderStatus.Paid;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<PayOrderResult>.Success(PayOrderResult.From(order));
CS
write_region "$F/GetOrderPayment/GetOrderPaymentHandler.cs" handler-body <<'CS'
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var order = await dbContext.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == message.OrderId, cancellationToken);
        if (order is null)
        {
            return Result<GetOrderPaymentResult>.Failure(Error.NotFound($"Order '{message.OrderId}' was not found."));
        }

        if (order.ChargeId is null)
        {
            return Result<GetOrderPaymentResult>.Failure(Error.Conflict($"Order '{message.OrderId}' has not been paid."));
        }

        var charge = await _paymentsClient.GetChargeAsync(order.ChargeId, cancellationToken);
        return Result<GetOrderPaymentResult>.Success(new GetOrderPaymentResult(charge.ChargeId, charge.Status));
CS
write_region "$F/QuoteDelivery/QuoteDeliveryHandler.cs" handler-body <<'CS'
        var quote = await _shippingClient.QuoteDeliveryAsync(message.PostalCode, cancellationToken);
        return Result<QuoteDeliveryResult>.Success(new QuoteDeliveryResult(quote.PriceCents, quote.Days));
CS
pass "handlers written"

step "dotnet build and dotnet test"
dotnet build "$SOL" -nologo -v q 2>&1 | tee "$WORK/build.log" | grep -E "warning|error|Build succeeded" | sort -u || true
grep -q "Build succeeded" "$WORK/build.log" || fail "build failed"
if grep -E "warning" "$WORK/build.log" | grep -qE "Resilience|Clients|PackRegistrations"; then fail "the pack's files have build warnings"; fi
pass "builds; no warnings in the pack's files"
dotnet test "$SOL" -nologo -v q 2>&1 | tee "$WORK/test.log" | grep -E "Passed!|Failed!|error" || true
grep -q "Failed!" "$WORK/test.log" && fail "tests failed"
grep -q "Passed!" "$WORK/test.log" || fail "no tests ran"
pass "tests pass"

step "PostgreSQL on port $PG_PORT, migrations, stub on $STUB_PORT, Api on $API_PORT"
docker rm -f "$PG" >/dev/null 2>&1 || true
docker run -d --name "$PG" -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=storefront -p "$PG_PORT:5432" postgres:17 >/dev/null
for _ in $(seq 1 60); do docker exec "$PG" pg_isready -U postgres -d storefront >/dev/null 2>&1 && break; sleep 1; done
sleep 2
ConnectionStrings__Default="$CONN" dotnet run --project "$SOL/src/$APP.Migrations" >"$WORK/migrations.log" 2>&1 || { cat "$WORK/migrations.log"; fail "migrations failed"; }
pass "migrations ran"
python3 "$HERE/stub.py" "$STUB_PORT" >"$WORK/stub.log" 2>&1 &
STUB_PID=$!
for _ in $(seq 1 20); do curl -sf "$STUB/__log" >/dev/null 2>&1 && break; sleep 0.5; done
curl -sf "$STUB/__log" >/dev/null || { cat "$WORK/stub.log"; fail "the stub did not start"; }
# The spec's base addresses are https://payments.internal and https://shipping.internal; this
# environment points both at the stub through configuration, as a deployment would.
ASPNETCORE_ENVIRONMENT=Development \
ConnectionStrings__Default="$CONN" \
Resilience__Clients__Payments__BaseAddress="$STUB" \
Resilience__Clients__Shipping__BaseAddress="$STUB" \
  dotnet run --no-build --project "$SOL/src/$APP.Api" --urls "$API" >"$WORK/api.log" 2>&1 &
API_PID=$!
for _ in $(seq 1 60); do curl -sf "$API/health/ready" >/dev/null 2>&1 && break; sleep 1; done
curl -sf "$API/health/ready" >/dev/null || { tail -40 "$WORK/api.log"; fail "the Api did not start"; }
pass "running"

step "1. a call that works: pay an order (POST /charges through the Payments client)"
call POST /api/v1/orders '{"customerEmail":"ada@example.com","amountCents":4200}'
[[ "$STATUS" == 201 ]] || fail "create order answered $STATUS"
ORDER=$(json payload id)
call PUT "/api/v1/orders/$ORDER/pay-order"
[[ "$STATUS" == 200 ]] || fail "pay-order answered $STATUS"
[[ "$(json payload status)" == "Paid" ]] || fail "the order is not Paid"
[[ "$(json payload chargeId)" == "ch_1" ]] || fail "the order did not keep the charge id"
[[ "$(stub_count POST /charges)" == 1 ]] || fail "the stub should have one POST /charges"
pass "order paid with charge ch_1; the base address came from configuration (Resilience__Clients__Payments__BaseAddress)"

step "2. the circuit breaker opens: GET /charges keeps failing (Payments: 50% of at least 4 calls, open for 3s)"
stub '{"route":"charges-get","mode":"down","status":500}'
call GET "/api/v1/orders/get-order-payment/$ORDER"
FIRST=$STATUS
CALLS_AFTER_FIRST=$(stub_count GET /charges/)
echo "  the stub saw $CALLS_AFTER_FIRST GET /charges/ch_1 for that one request (the retries, until the circuit opened)"
[[ "$FIRST" == 503 || "$FIRST" == 502 ]] || fail "a failing downstream should answer 502 or 503, not $FIRST"
(( CALLS_AFTER_FIRST >= 2 )) || fail "the first request should have been retried"
call GET "/api/v1/orders/get-order-payment/$ORDER"
[[ "$STATUS" == 503 ]] || fail "with the circuit open the Api should answer 503, not $STATUS"
[[ "$(json code)" == "downstream_circuitopen" ]] || fail "the problem should say the circuit is open"
[[ -n "$RETRY_AFTER" ]] || fail "503 should carry Retry-After"
lt "$SECONDS_TAKEN" 0.5 || fail "an open circuit should fail fast, took ${SECONDS_TAKEN}s"
[[ "$(stub_count GET /charges/)" == "$CALLS_AFTER_FIRST" ]] || fail "with the circuit open no call should reach the stub"
pass "open: 503 in ${SECONDS_TAKEN}s, Retry-After: $RETRY_AFTER, and the stub saw no new call"

step "3. the circuit closes again: after the 3s break the service is back"
stub '{"route":"charges-get","mode":"ok"}'
sleep 3.5
call GET "/api/v1/orders/get-order-payment/$ORDER"
[[ "$STATUS" == 200 ]] || fail "after the break the trial call should succeed, got $STATUS"
[[ "$(stub_count GET /charges/)" == $((CALLS_AFTER_FIRST + 1)) ]] || fail "the trial call should reach the stub once"
call GET "/api/v1/orders/get-order-payment/$ORDER"
[[ "$STATUS" == 200 ]] || fail "the circuit should be closed again"
pass "half-open trial succeeded; closed again"

step "4. retries: GET /charges fails twice (503), then works"
stub_reset
stub '{"route":"charges-get","mode":"fail","failures":2,"status":503}'
call GET "/api/v1/orders/get-order-payment/$ORDER"
[[ "$STATUS" == 200 ]] || fail "the retries should have recovered, got $STATUS"
[[ "$(json payload chargeId)" == "ch_1" ]] || fail "wrong payload"
[[ "$(stub_count GET /charges/)" == 3 ]] || fail "the stub should have seen 3 calls (2 failures + 1 success), saw $(stub_count GET /charges/)"
pass "200 after 2 failed attempts; the stub saw 3 calls"

step "5. POST is not retried (retry.unsafeMethods: false): one 503 from POST /charges"
call POST /api/v1/orders '{"customerEmail":"grace@example.com","amountCents":1500}'
ORDER2=$(json payload id)
stub_reset
stub '{"route":"charges-post","mode":"fail","failures":1,"status":503}'
call PUT "/api/v1/orders/$ORDER2/pay-order"
[[ "$STATUS" == 502 ]] || fail "a failed POST should answer 502, got $STATUS"
[[ "$(json code)" == "downstream_badresponse" ]] || fail "the problem should say the response was bad"
[[ "$(stub_count POST /charges)" == 1 ]] || fail "a POST must not be retried; the stub saw $(stub_count POST /charges)"
call GET "/api/v1/orders/$ORDER2"
[[ "$(json payload status)" == "Placed" ]] || fail "the order should still be Placed"
pass "502, one call only (so the app-wide standard handler, which retries POST, is not stacked on this client), order still Placed"

step "6. timeouts: the shipping service hangs for 5s (Shipping: 1s per attempt, 1 retry, 2.5s in all)"
stub '{"route":"quotes","mode":"slow","delay":5}'
call GET "/api/v1/orders/quote-delivery?postalCode=2196"
[[ "$STATUS" == 504 ]] || fail "a hung downstream should answer 504, got $STATUS"
[[ "$(json code)" == "downstream_timedout" ]] || fail "the problem should say it timed out"
TIMED_OUT_AFTER=$SECONDS_TAKEN
lt "$SECONDS_TAKEN" 3.5 || fail "the timeouts should answer within 3.5s, took ${SECONDS_TAKEN}s"
lt 1.9 "$SECONDS_TAKEN" || fail "two 1s attempts should take about 2.2s, took ${SECONDS_TAKEN}s"
[[ "$(stub_count GET /quotes/)" == 2 ]] || fail "the stub should have seen 2 attempts, saw $(stub_count GET /quotes/)"
stub '{"route":"quotes","mode":"ok"}'
call GET "/api/v1/orders/quote-delivery?postalCode=2196"
[[ "$STATUS" == 200 && "$(json payload priceCents)" == 9900 ]] || fail "the quote should work again"
pass "504 in ${TIMED_OUT_AFTER}s instead of 5s, after 2 attempts; then 200"

step "stop the Api, the stub and PostgreSQL"
kill "$API_PID" "$STUB_PID" 2>/dev/null || true
API_PID="" STUB_PID=""
docker rm -f "$PG" >/dev/null

step "the other adapter and architecture: apply + build"
# variant KEY VALUE: the sample spec with one setting changed, the pack by absolute path.
variant() {
  python3 - "$HERE/storefront.yaml" "$1" "$2" "$HERE/../../luna-resilience" <<'PY'
import re, sys
src, key, value, pack = sys.argv[1:]
text = open(src).read().replace("source: ../../luna-resilience", "source: " + pack)
if re.search(r"^" + key + ":", text, re.M):
    text = re.sub(r"^" + key + r":.*$", key + ": " + value, text, flags=re.M)
else:
    text = text.replace("persistence: efcore-postgres\n", "persistence: efcore-postgres\n" + key + ": " + value + "\n")
sys.stdout.write(text)
PY
}
for setting in "adapter wolverine" "architecture vertical-slice" "apiStyle controllers"; do
  read -r key value <<<"$setting"
  dir="$WORK/variants/$value"
  mkdir -p "$dir"
  variant "$key" "$value" > "$dir/storefront.yaml"
  (cd "$dir" && $LUNA apply storefront.yaml --output "$dir/out") > "$dir/apply.log" 2>&1 || { tail -20 "$dir/apply.log"; fail "apply failed with $key: $value"; }
  dotnet build "$dir/out/$APP" -nologo -v q > "$dir/build.log" 2>&1 || { grep -E "error" "$dir/build.log" | sort -u | head; fail "build failed with $key: $value"; }
  if grep -E "warning" "$dir/build.log" | grep -qE "Resilience|Clients|PackRegistrations"; then fail "pack warnings with $key: $value"; fi
  pass "$key: $value applies and builds, no warnings in the pack's files"
done

step "validate explains broken specs"
for bad in bad-misspelt-key.yaml bad-value.yaml; do
  if (cd "$HERE" && $LUNA validate "$bad") > "$WORK/$bad.log" 2>&1; then fail "$bad should not validate"; fi
  sed 's/^/  /' "$WORK/$bad.log" | head -4
done
grep -q "Did you mean 'circuitBreaker'" "$WORK/bad-misspelt-key.yaml.log" || fail "no did-you-mean for circutBreaker"
grep -q "should be a duration" "$WORK/bad-value.yaml.log" || fail "no message for the bad delay"
grep -q "allowed: GET, POST, PUT, PATCH, DELETE" "$WORK/bad-value.yaml.log" || fail "no message for the bad method"
pass "both broken specs are refused with a clear message"

printf '\nluna-resilience: all checks passed.\n'
