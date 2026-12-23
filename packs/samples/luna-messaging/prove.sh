#!/usr/bin/env bash
LUNA_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"   # the ArchitectLuna repo; build it first: dotnet build ArchitectLuna.slnx
# Proves the luna-messaging pack end to end on the shopfront sample:
#   apply -> write the hand-written code -> build -> test -> Postgres -> migrations -> run the Api, then
#   1. a command saves its data and its outbox row in one transaction (a failing save leaves neither)
#   2. the dispatcher delivers the event and the consumer runs once
#   3. one message id posted twice (and ten times at once) is accepted every time, processed once
#   4. a crash after the commit and before dispatch: the message is retried, survives two kills and
#      restarts, and is delivered and consumed exactly once
#   5. two Api instances dispatching at the same time send every message once, in order
#   6. old rows are cleaned up after the retention
# then applies and builds the other shapes (wolverine, vertical slice + controllers, SQL Server) and
# checks each adds no build warning to the same spec without the pack, and
#   7. runs the Wolverine variant: an order's event is delivered and consumed once, a redelivery isn't.
# Needs: .NET 10 SDK, Docker, curl, jq, openssl, python3 with PyYAML.
# Exits non-zero on the first failed check. Usage: prove.sh [--skip-variants | --variants-only]
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LUNA="${LUNA:-dotnet $LUNA_REPO/src/ArchitectLuna.Cli/bin/Debug/net10.0/architect-luna.dll}"
WORK="${WORK:-/tmp/luna-messaging/prove}"
APP=Shopfront
SOL="$WORK/$APP"
PG_CONTAINER=luna-luna-messaging-pg
PG_PORT=55432
PORT_A=5102
PORT_B=5112
DEAD_PORT=5199                       # nothing listens here: deliveries to it fail
KEY="prove-signing-key-not-a-secret" # Messaging:SigningKey, the same on both sides
CONN="Host=127.0.0.1;Port=$PG_PORT;Database=shopfront;Username=postgres;Password=postgres"
INBOX_PATH=/api/v1/messages/inbox
TYPE=orders.order-placed.v1
SKIP_VARIANTS=false
VARIANTS_ONLY=false
[[ "${1:-}" == "--skip-variants" ]] && SKIP_VARIANTS=true
[[ "${1:-}" == "--variants-only" ]] && VARIANTS_ONLY=true

PIDS=()
cleanup() {
  for pid in "${PIDS[@]:-}"; do [[ -n "$pid" ]] && kill "$pid" 2>/dev/null || true; done
  pkill -f "$APP.Api.*--urls" 2>/dev/null || true
  docker rm -f "$PG_CONTAINER" >/dev/null 2>&1 || true
}
trap cleanup EXIT

step() { printf '\n=== %s\n' "$*"; }
pass() { printf '  ok   %s\n' "$*"; }
fail() { printf '  FAIL %s\n' "$*" >&2; exit 1; }
expect() { # expect <description> <actual> <expected>
  if [[ "$2" == "$3" ]]; then pass "$1: $2"; else fail "$1: got '$2', expected '$3'"; fi
}
sql() { docker exec "$PG_CONTAINER" psql -U postgres -d shopfront -tAc "$1"; }
wait_for() { # wait_for <description> <seconds> <command...>
  local what="$1" seconds="$2"; shift 2
  for ((i = 0; i < seconds * 4; i++)); do
    if "$@" >/dev/null 2>&1; then pass "$what"; return 0; fi
    sleep 0.25
  done
  fail "$what (waited ${seconds}s)"
}

# start_api <name> <port> [VAR=value ...]: runs the Api in the background, logs to $WORK/api-<name>.log.
start_api() {
  local name="$1" port="$2"; shift 2
  (cd "$SOL" && env ASPNETCORE_ENVIRONMENT=Development \
      ConnectionStrings__Default="$CONN" \
      Messaging__SigningKey="$KEY" \
      Messaging__Outbox__DefaultDestination="http://127.0.0.1:$PORT_A$INBOX_PATH" \
      Messaging__Outbox__PollInterval=00:00:00.200 \
      "$@" \
      dotnet run --no-build --no-launch-profile --project "src/$APP.Api" --urls "http://127.0.0.1:$port" \
      >"$WORK/api-$name.log" 2>&1) &
  PIDS+=($!)
  wait_for "Api $name is ready on :$port" 60 curl -fs "http://127.0.0.1:$port/health/ready"
}
# kill_api <port> [signal]: stops the Api listening on <port> (the app process itself, not just 'dotnet run').
kill_api() {
  pkill "-${2:-TERM}" -f "$APP.Api.*--urls http://127.0.0.1:$1" || true
  for ((i = 0; i < 40; i++)); do curl -fs "http://127.0.0.1:$1/health/live" >/dev/null 2>&1 || return 0; sleep 0.25; done
  fail "Api on :$1 didn't stop"
}

place_order() { # place_order <port> <reference> [correlation id] -> prints "<http status> <body>"
  curl -s -o "$WORK/last.json" -w '%{http_code}' -X POST "http://127.0.0.1:$1/api/v1/orders/place-order" \
    -H 'Content-Type: application/json' -H "X-Correlation-ID: ${3:-prove-$2}" \
    -d "{\"reference\":\"$2\",\"customerId\":\"7a0e6b1e-4a7c-4c39-9a45-1f6f0f2b9c11\",\"totalCents\":2599}"
  printf ' %s' "$(cat "$WORK/last.json")"
}
post_message() { # post_message <message id> <type> <body> [signature] -> prints the http status, body in $WORK/inbox.json
  local sig="${4-$(printf '%s' "$1.$2.$3" | openssl dgst -sha256 -hmac "$KEY" | awk '{print "sha256=" $NF}')}"
  curl -s -o "$WORK/inbox.json" -w '%{http_code}' -X POST "http://127.0.0.1:$PORT_A$INBOX_PATH" \
    -H 'Content-Type: application/json' -H "Luna-Message-Id: $1" -H "Luna-Message-Type: $2" \
    -H "Luna-Signature: $sig" -d "$3"
}
order_id() { sql "SELECT \"Id\" FROM \"Orders\" WHERE \"Reference\" = '$1'"; }
outbox_sent() { [[ "$(sql "SELECT count(*) FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' = '$1' AND \"SentAt\" IS NOT NULL")" == 1 ]]; }
shipments() { sql "SELECT count(*) FROM \"Shipments\" WHERE \"Reference\" = '$1'"; }

# ---------------------------------------------------------------------------------------------------
if [[ "$VARIANTS_ONLY" == false ]]; then
step "Apply the spec into $WORK"
rm -rf "$WORK" && mkdir -p "$WORK"
$LUNA apply "$HERE/shopfront.yaml" --output "$WORK"

step "Write the hand-written code: PlaceOrder's handler body and the CreateShipment consumer"
python3 - "$SOL" <<'PY'
import pathlib, re, sys
sol = pathlib.Path(sys.argv[1])
handler = sol / "src/Shopfront.Application/Features/Orders/PlaceOrder/PlaceOrderHandler.cs"
body = '''// <architect:region name="handler-body">
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var order = new Order
        {
            Id = Guid.NewGuid(),
            Reference = message.Reference,
            CustomerId = message.CustomerId,
            TotalCents = message.TotalCents,
        };
        dbContext.Orders.Add(order);

        // The event joins the order in this context: one SaveChangesAsync, one transaction, both or neither.
        _outbox.Add(dbContext, new OrderPlaced(order.Id, order.Reference, order.CustomerId, order.TotalCents));
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<PlaceOrderResult>.Success(new PlaceOrderResult(order.Id));
        // </architect:region>'''
text = handler.read_text()
text, n = re.subn(r'// <architect:region name="handler-body">.*?// </architect:region>', lambda _: body, text, flags=re.S)
assert n == 1, "handler-body region not found"
handler.write_text(text)

consumer = sol / "src/Shopfront.Application/Features/Fulfilment/Inbound/CreateShipment.cs"
consumer.write_text('''using Shopfront.Application.Common.Messaging;
using Shopfront.Domain.Entities;

namespace Shopfront.Application.Features.Fulfilment.Inbound;

/// <summary>Opens a shipment for each placed order. Runs once per message id: the inbox sees to that.</summary>
public sealed class CreateShipment : IMessageConsumer<OrderPlaced>
{
    public Task ConsumeAsync(ConsumeContext<OrderPlaced> context, CancellationToken cancellationToken)
    {
        context.DbContext.Shipments.Add(new Shipment
        {
            Id = Guid.NewGuid(),
            OrderId = context.Message.OrderId,
            Reference = context.Message.Reference,
            Status = "Pending",
        });
        return Task.CompletedTask; // the inbox saves this with the message id, in one transaction
    }
}
''')
PY
pass "handler body and consumer written"

step "Build and test"
dotnet build "$SOL" -warnaserror 2>&1 | tail -3
dotnet test "$SOL" >"$WORK/test.log" 2>&1 || { tail -30 "$WORK/test.log"; fail "dotnet test failed"; }
grep -E "Passed!|Failed!" "$WORK/test.log" | sed 's/^ *//'
pass "build (warnings as errors) and tests"

step "Start PostgreSQL ($PG_CONTAINER on :$PG_PORT) and run the Migrations project"
docker rm -f "$PG_CONTAINER" >/dev/null 2>&1 || true
docker run -d --name "$PG_CONTAINER" -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=shopfront -p "$PG_PORT:5432" postgres:17 >/dev/null
wait_for "Postgres accepts connections" 60 docker exec "$PG_CONTAINER" pg_isready -U postgres -d shopfront
sleep 1
(cd "$SOL" && ConnectionStrings__Default="$CONN" dotnet run --project "src/$APP.Migrations" 2>&1 | tail -2)
expect "tables made by the migration" "$(sql "SELECT string_agg(table_name, ',' ORDER BY table_name) FROM information_schema.tables WHERE table_name IN ('OutboxMessages','InboxMessages')")" "InboxMessages,OutboxMessages"

# ---------------------------------------------------------------------------------------------------
step "1. The order and its outbox row are saved in one transaction"
# The dispatcher is off for this check, so the outbox row stays as the command left it.
start_api A "$PORT_A" Messaging__Outbox__Enabled=false
out="$(place_order "$PORT_A" A-1 corr-a-1)"
expect "PlaceOrder A-1 answers" "${out%% *}" 201
expect "orders with reference A-1" "$(sql "SELECT count(*) FROM \"Orders\" WHERE \"Reference\" = 'A-1'")" 1
expect "outbox rows for A-1 (type, unsent, its order id)" \
  "$(sql "SELECT \"Type\" || ' sent=' || (\"SentAt\" IS NOT NULL) || ' order=' || (\"Payload\"::jsonb->>'orderId') FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' = 'A-1'")" \
  "$TYPE sent=false order=$(order_id A-1)"
expect "the outbox row was written by the same transaction (same xmin as the order row)" \
  "$(sql "SELECT (SELECT xmin::text FROM \"Orders\" WHERE \"Reference\" = 'A-1') = (SELECT xmin::text FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' = 'A-1')")" t
# The same reference again: the unique index refuses the order, so the event added beside it is not stored either.
before="$(sql "SELECT count(*) FROM \"OutboxMessages\"")"
out="$(place_order "$PORT_A" A-1 corr-a-1-again)"
code="${out%% *}"; [[ "$code" =~ ^(4|5) ]] && pass "PlaceOrder A-1 again fails ($code)" || fail "PlaceOrder A-1 again answered $code"
expect "orders with reference A-1 after the failed save" "$(sql "SELECT count(*) FROM \"Orders\" WHERE \"Reference\" = 'A-1'")" 1
expect "outbox rows after the failed save (unchanged)" "$(sql "SELECT count(*) FROM \"OutboxMessages\"")" "$before"
expect "outbox rows carrying the failed call's correlation id" "$(sql "SELECT count(*) FROM \"OutboxMessages\" WHERE \"CorrelationId\" = 'corr-a-1-again'")" 0
kill_api "$PORT_A"

# ---------------------------------------------------------------------------------------------------
step "2. The dispatcher delivers it and the consumer runs once"
start_api A "$PORT_A"
wait_for "A-1's outbox row is marked sent" 30 outbox_sent A-1
msg_a1="$(sql "SELECT \"MessageId\" FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' = 'A-1'")"
expect "inbox row for A-1's message id (type, consumer)" "$(sql "SELECT \"Type\" || ' ' || \"Consumer\" FROM \"InboxMessages\" WHERE \"MessageId\" = '$msg_a1'")" "$TYPE CreateShipment"
expect "shipments for A-1" "$(shipments A-1)" 1
expect "the shipment's order id" "$(sql "SELECT \"OrderId\" FROM \"Shipments\" WHERE \"Reference\" = 'A-1'")" "$(order_id A-1)"
expect "correlation id carried order -> outbox -> inbox -> shipment" \
  "$(sql "SELECT o.\"CorrelationId\" || '|' || i.\"CorrelationId\" || '|' || s.\"CorrelationId\" FROM \"OutboxMessages\" o JOIN \"InboxMessages\" i ON i.\"MessageId\" = o.\"MessageId\" JOIN \"Shipments\" s ON s.\"Reference\" = 'A-1' WHERE o.\"MessageId\" = '$msg_a1'")" \
  "corr-a-1|corr-a-1|corr-a-1"
expect "tries it took" "$(sql "SELECT \"Attempts\" FROM \"OutboxMessages\" WHERE \"MessageId\" = '$msg_a1'")" 1
out="$(place_order "$PORT_A" A-2)"; expect "PlaceOrder A-2 answers" "${out%% *}" 201
wait_for "A-2 delivered" 30 outbox_sent A-2
expect "shipments for A-2" "$(shipments A-2)" 1

# ---------------------------------------------------------------------------------------------------
step "3. One message id posted twice is accepted twice and processed once"
mid="$(python3 -c 'import uuid; print(uuid.uuid4())')"
oid="$(python3 -c 'import uuid; print(uuid.uuid4())')"
body="{\"orderId\":\"$oid\",\"reference\":\"MANUAL-1\",\"customerId\":\"$oid\",\"totalCents\":100}"
expect "first post" "$(post_message "$mid" "$TYPE" "$body") $(jq -r .status "$WORK/inbox.json")" "200 processed"
expect "second post, same id" "$(post_message "$mid" "$TYPE" "$body") $(jq -r .status "$WORK/inbox.json")" "200 duplicate"
expect "shipments for MANUAL-1 (the consumer's side effect)" "$(shipments MANUAL-1)" 1
expect "inbox rows for that id" "$(sql "SELECT count(*) FROM \"InboxMessages\" WHERE \"MessageId\" = '$mid'")" 1
# Ten copies of a new message at the same moment: the unique key lets one through.
mid2="$(python3 -c 'import uuid; print(uuid.uuid4())')"
body2="${body//MANUAL-1/MANUAL-2}"
sig2="$(printf '%s' "$mid2.$TYPE.$body2" | openssl dgst -sha256 -hmac "$KEY" | awk '{print "sha256=" $NF}')"
seq 1 10 | xargs -P 10 -I{} curl -s -o /dev/null -w '%{http_code}\n' -X POST "http://127.0.0.1:$PORT_A$INBOX_PATH" \
  -H 'Content-Type: application/json' -H "Luna-Message-Id: $mid2" -H "Luna-Message-Type: $TYPE" -H "Luna-Signature: $sig2" -d "$body2" \
  >"$WORK/burst.txt"
expect "answers to 10 simultaneous copies" "$(sort "$WORK/burst.txt" | uniq -c | awk '{print $2 "x" $1}' | paste -sd' ')" "200x10"
expect "shipments for MANUAL-2" "$(shipments MANUAL-2)" 1
expect "processed log lines for MANUAL-2's id" "$(grep -c "Processed .*$mid2" "$WORK/api-A.log")" 1
# What the inbox refuses: a wrong signature, an unknown type, a missing id, a body that doesn't fit.
expect "wrong signature" "$(post_message "$(python3 -c 'import uuid; print(uuid.uuid4())')" "$TYPE" "$body" sha256=00)" 401
expect "unknown message type" "$(post_message "$(python3 -c 'import uuid; print(uuid.uuid4())')" no.such.type "$body")" 422
expect "no message id" "$(curl -s -o /dev/null -w '%{http_code}' -X POST "http://127.0.0.1:$PORT_A$INBOX_PATH" -H 'Content-Type: application/json' -H "Luna-Message-Type: $TYPE" -d "$body")" 400
expect "body that isn't the message" "$(post_message "$(python3 -c 'import uuid; print(uuid.uuid4())')" "$TYPE" '{"orderId":"not-a-guid"}')" 400
expect "shipments after the refused posts (unchanged)" "$(sql "SELECT count(*) FROM \"Shipments\"")" 4
kill_api "$PORT_A"

# ---------------------------------------------------------------------------------------------------
step "4. Crash after the commit, before dispatch: retried, survives restarts, delivered and consumed once"
start_api A "$PORT_A" Messaging__Outbox__Enabled=false
out="$(place_order "$PORT_A" C-1)"; expect "PlaceOrder C-1 answers" "${out%% *}" 201
sleep 1
expect "C-1 committed but not sent" "$(sql "SELECT count(*) FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' = 'C-1' AND \"SentAt\" IS NULL")" 1
kill_api "$PORT_A" KILL
pass "Api killed (SIGKILL) with C-1 unsent"
# Restart with a receiver that isn't there: the dispatcher retries with backoff, and the message waits.
start_api A "$PORT_A" Messaging__Outbox__DefaultDestination="http://127.0.0.1:$DEAD_PORT$INBOX_PATH" \
  Messaging__Outbox__RetryBaseDelay=00:00:00.200 Messaging__Outbox__MaxRetryDelay=00:00:01
retried() { [[ "$(sql "SELECT \"Attempts\" >= 3 AND \"SentAt\" IS NULL AND \"LastError\" IS NOT NULL AND \"NextAttemptAt\" IS NOT NULL FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' = 'C-1'")" == t ]]; }
wait_for "C-1 failed 3+ times against a dead receiver, kept with LastError and NextAttemptAt" 30 retried
echo "  last error: $(sql "SELECT left(\"LastError\", 120) FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' = 'C-1'")"
expect "shipments for C-1 while the receiver is down" "$(shipments C-1)" 0
kill_api "$PORT_A" KILL
pass "Api killed (SIGKILL) again mid-retry"
attempts_before="$(sql "SELECT \"Attempts\" FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' = 'C-1'")"
start_api A "$PORT_A"
wait_for "C-1 delivered after the restart" 30 outbox_sent C-1
expect "shipments for C-1" "$(shipments C-1)" 1
msg_c1="$(sql "SELECT \"MessageId\" FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' = 'C-1'")"
expect "inbox rows for C-1's message id" "$(sql "SELECT count(*) FROM \"InboxMessages\" WHERE \"MessageId\" = '$msg_c1'")" 1
expect "tries: the failed ones plus the one that worked" "$(sql "SELECT \"Attempts\" FROM \"OutboxMessages\" WHERE \"MessageId\" = '$msg_c1'")" "$((attempts_before + 1))"
expect "LastError cleared once sent" "$(sql "SELECT \"LastError\" IS NULL FROM \"OutboxMessages\" WHERE \"MessageId\" = '$msg_c1'")" t

# ---------------------------------------------------------------------------------------------------
step "5. Two instances dispatching at once: every message sent once, in order"
start_api B "$PORT_B"
for i in $(seq 1 40); do
  port=$PORT_A; ((i % 2)) || port=$PORT_B
  out="$(place_order "$port" "M-$i")"; [[ "${out%% *}" == 201 ]] || fail "PlaceOrder M-$i on :$port answered ${out%% *}"
done
pass "40 orders placed, alternating between :$PORT_A and :$PORT_B"
all_sent() { [[ "$(sql "SELECT count(*) FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' LIKE 'M-%' AND \"SentAt\" IS NOT NULL")" == 40 ]]; }
wait_for "all 40 marked sent" 60 all_sent
expect "M-* outbox rows sent on the first try" "$(sql "SELECT count(*) FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' LIKE 'M-%' AND \"Attempts\" = 1")" 40
expect "M-* shipments (one per order)" "$(sql "SELECT count(*) || '/' || count(DISTINCT \"OrderId\") FROM \"Shipments\" WHERE \"Reference\" LIKE 'M-%'")" "40/40"
expect "deliveries the inbox saw twice (both logs)" "$(cat "$WORK/api-A.log" "$WORK/api-B.log" | grep -c "Duplicate .*order-placed" || true)" 0
expect "messages sent out of sequence order" "$(sql "SELECT count(*) FROM (SELECT \"SentAt\" < lag(\"SentAt\") OVER (ORDER BY \"Sequence\") AS early FROM \"OutboxMessages\" WHERE \"SentAt\" IS NOT NULL) t WHERE early")" 0
echo "  sent by A: $(grep -c "Sent .*order-placed" "$WORK/api-A.log" || true), by B: $(grep -c "Sent .*order-placed" "$WORK/api-B.log" || true) (whichever holds the lock sends)"
kill_api "$PORT_B"
kill_api "$PORT_A"

# ---------------------------------------------------------------------------------------------------
step "6. Cleanup removes sent outbox rows and inbox rows past the retention"
expect "rows before (sent outbox, inbox)" "$(sql "SELECT (SELECT count(*) FROM \"OutboxMessages\" WHERE \"SentAt\" IS NOT NULL) || ',' || (SELECT count(*) FROM \"InboxMessages\")")" "43,45"
start_api A "$PORT_A" Messaging__Outbox__Enabled=false
out="$(place_order "$PORT_A" K-1)"; expect "PlaceOrder K-1 (stays unsent)" "${out%% *}" 201
kill_api "$PORT_A"
start_api A "$PORT_A" Messaging__Outbox__Enabled=false Messaging__Cleanup__Retention=00:00:01 Messaging__Cleanup__Interval=00:00:01
cleaned() { [[ "$(sql "SELECT (SELECT count(*) FROM \"OutboxMessages\" WHERE \"SentAt\" IS NOT NULL) + (SELECT count(*) FROM \"InboxMessages\")")" == 0 ]]; }
wait_for "sent outbox rows and inbox rows removed" 30 cleaned
expect "unsent outbox rows kept" "$(sql "SELECT count(*) FROM \"OutboxMessages\" WHERE \"SentAt\" IS NULL")" 1
kill_api "$PORT_A"

step "Shopfront: every check passed"
fi

# ---------------------------------------------------------------------------------------------------
if [[ "$SKIP_VARIANTS" == true ]]; then exit 0; fi
mkdir -p "$WORK/variants"
step "Other shapes: apply, write the same code, build; no warning the same spec without the pack doesn't have"
# The same spec without the pack (no packs:, no luna-messaging/* keys): the warnings it builds with today.
strip_pack() { python3 -c '
import sys, yaml
def strip(node):
    if isinstance(node, dict):
        return {k: strip(v) for k, v in node.items() if k != "packs" and not str(k).startswith("luna-messaging/")}
    if isinstance(node, list):
        return [strip(v) for v in node]
    return node
print(yaml.safe_dump(strip(yaml.safe_load(open(sys.argv[1]))), sort_keys=False))' "$1"; }
warnings_of() { { grep -oE "warning [A-Z]+[0-9]+: [^[]*" "$1" || true; } | sed 's|/tmp/[^ ]*/||g' | sort -u; }
# variant <name> <sed script for the spec> <handler db factory> <outbox> <entities namespace>
variant() {
  local name="$1" edit="$2" factory="$3" outbox="$4" entities="$5"
  local dir="$WORK/variants/$name"
  rm -rf "$dir" && mkdir -p "$dir/baseline"
  sed -e "s|source: ../../luna-messaging|source: $HERE/../../luna-messaging|" -e "$edit" "$HERE/shopfront.yaml" >"$dir/spec.yaml"
  $LUNA apply "$dir/spec.yaml" --output "$dir" --no-format >"$dir/apply.log" 2>&1 || { cat "$dir/apply.log"; fail "$name: apply"; }
  local sol="$dir/$APP"
  python3 - "$sol" "$factory" "$outbox" "$entities" <<'PY'
import pathlib, re, sys
sol, factory, outbox, entities = pathlib.Path(sys.argv[1]), sys.argv[2], sys.argv[3], sys.argv[4]
handler = next(sol.rglob("PlaceOrderHandler.cs"))
body = f'''// <architect:region name="handler-body">
        await using var dbContext = await {factory}.CreateDbContextAsync(cancellationToken);
        var order = new Order {{ Id = Guid.NewGuid(), Reference = message.Reference, CustomerId = message.CustomerId, TotalCents = message.TotalCents }};
        dbContext.Orders.Add(order);
        {outbox}.Add(dbContext, new OrderPlaced(order.Id, order.Reference, order.CustomerId, order.TotalCents));
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<PlaceOrderResult>.Success(new PlaceOrderResult(order.Id));
        // </architect:region>'''
text, n = re.subn(r'// <architect:region name="handler-body">.*?// </architect:region>', lambda _: body, handler.read_text(), flags=re.S)
assert n == 1
handler.write_text(text)
consumer = next(sol.rglob("CreateShipment.cs"))
text = consumer.read_text().replace("using ", f"using {entities};\nusing ", 1)
text = re.sub(r'// var message.*?throw new NotImplementedException\([^;]*\);',
  'context.DbContext.Shipments.Add(new Shipment { Id = Guid.NewGuid(), OrderId = context.Message.OrderId, Reference = context.Message.Reference, Status = "Pending" });\n        return Task.CompletedTask;',
  text, flags=re.S)
consumer.write_text(text)
PY
  dotnet build "$sol" >"$dir/build.log" 2>&1 || { grep -E " error " "$dir/build.log" | sort -u | head -20; fail "$name: build"; }
  strip_pack "$dir/spec.yaml" >"$dir/baseline/spec.yaml"
  $LUNA apply "$dir/baseline/spec.yaml" --output "$dir/baseline" --no-format >"$dir/baseline/apply.log" 2>&1 || { cat "$dir/baseline/apply.log"; fail "$name: baseline apply"; }
  dotnet build "$dir/baseline/$APP" >"$dir/baseline/build.log" 2>&1 || fail "$name: baseline build"
  local new; new="$(comm -23 <(warnings_of "$dir/build.log") <(warnings_of "$dir/baseline/build.log"))"
  [[ -z "$new" ]] || { echo "$new"; fail "$name: warnings the pack added"; }
  local files; files="$(find "$sol/src" \( -path '*/Messaging/*.cs' -o -path '*/IntegrationEvents/*.cs' -o -path '*/Inbound/*.cs' \) | wc -l)"
  local existing; existing="$(warnings_of "$dir/baseline/build.log" | wc -l)"
  pass "$name: $files pack files, built, no new warnings ($existing warning(s) the baseline has too)"
}
variant wolverine-clean-minimal  's/^adapter: mediator/adapter: wolverine/' dbContextFactory outbox Shopfront.Domain.Entities
variant mediator-slice-controllers 's/^adapter: mediator/adapter: mediator\narchitecture: vertical-slice\napiStyle: controllers/' _dbContextFactory _outbox Shopfront.Persistence.Entities
variant wolverine-slice-minimal  's/^adapter: mediator/adapter: wolverine\narchitecture: vertical-slice/' dbContextFactory outbox Shopfront.Persistence.Entities
variant mediator-sqlserver       's/^persistence: efcore-postgres/persistence: efcore-sqlserver/' _dbContextFactory _outbox Shopfront.Domain.Entities
variant wolverine-sqlserver-controllers 's/^adapter: mediator/adapter: wolverine\napiStyle: controllers/; s/^persistence: efcore-postgres/persistence: efcore-sqlserver/' dbContextFactory outbox Shopfront.Domain.Entities

step "All variants built"

# ---------------------------------------------------------------------------------------------------
step "7. The Wolverine variant runs the same flow: order -> outbox -> inbox -> shipment, once"
SOL="$WORK/variants/wolverine-clean-minimal/$APP"
docker rm -f "$PG_CONTAINER" >/dev/null 2>&1 || true
docker run -d --name "$PG_CONTAINER" -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=shopfront -p "$PG_PORT:5432" postgres:17 >/dev/null
wait_for "Postgres accepts connections" 60 docker exec "$PG_CONTAINER" pg_isready -U postgres -d shopfront
sleep 1
(cd "$SOL" && ConnectionStrings__Default="$CONN" dotnet run --project "src/$APP.Migrations" >"$WORK/variants/wolverine-migrations.log" 2>&1) || fail "Wolverine variant: migrations"
start_api W "$PORT_A"
out="$(place_order "$PORT_A" W-1)"; expect "PlaceOrder W-1 answers (Wolverine)" "${out%% *}" 201
wait_for "W-1 delivered" 30 outbox_sent W-1
expect "shipments for W-1" "$(shipments W-1)" 1
mid="$(sql "SELECT \"MessageId\" FROM \"OutboxMessages\" WHERE \"Payload\"::jsonb->>'reference' = 'W-1'")"
body="$(sql "SELECT \"Payload\" FROM \"OutboxMessages\" WHERE \"MessageId\" = '$mid'")"
expect "W-1's message posted again by hand" "$(post_message "$mid" "$TYPE" "$body") $(jq -r .status "$WORK/inbox.json")" "200 duplicate"
expect "shipments for W-1 after the redelivery" "$(shipments W-1)" 1
kill_api "$PORT_A"
step "Wolverine variant: every check passed"
