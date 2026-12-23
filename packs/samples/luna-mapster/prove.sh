#!/usr/bin/env bash
LUNA_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"   # the ArchitectLuna repo; build it first: dotnet build ArchitectLuna.slnx
# Proves the luna-mapster pack end to end:
#   1. applies bookshop.yaml twice: with the pack, and the same spec with its packs: entry dropped;
#   2. writes the three bespoke handler bodies into both (fill_handlers.py), builds and tests both;
#   3. starts PostgreSQL in Docker, runs each solution's Migrations project into its own database;
#   4. starts both APIs and sends both the same requests (create, get, list, update, the bespoke
#      operations, and errors), checks the answers, and compares the two runs (compare.py): the JSON,
#      status codes and Location headers must be identical;
#   5. shows the SQL of SearchBooks, whose Projection Mapster built, and checks it reads only the
#      result's columns (EF Core translated it; nothing was evaluated in the app);
#   6. breaks a mapping on purpose and checks that dotnet test and the app's startup both fail;
#   7. applies, builds and tests the other adapter, architecture, API style, persistence and the
#      projection option, each with no more warnings than the same spec without the pack.
# Exits non-zero on the first failure. Needs .NET 10, Docker and jq.
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LUNA=(dotnet "${LUNA_CLI:-$LUNA_REPO/src/ArchitectLuna.Cli/bin/Debug/net10.0/architect-luna.dll}")
WORK="${WORK:-/tmp/luna-mapster/prove}"
PG_CONTAINER=luna-luna-mapster-pg
PG_PORT=55435
API_PORT=5105      # the API with the pack
STOCK_PORT=5106    # the same spec without it
PIDS=()

step() { printf '\n== %s\n' "$*"; }
fail() { printf 'FAIL: %s\n' "$*" >&2; exit 1; }

cleanup() {
  for pid in "${PIDS[@]}"; do kill "$pid" 2>/dev/null || true; done
  docker rm -f "$PG_CONTAINER" >/dev/null 2>&1 || true
}
trap cleanup EXIT

step "Apply the spec with the pack and without it"
rm -rf "$WORK" && mkdir -p "$WORK/pack" "$WORK/stock"
sed "s#\.\./\.\./luna-mapster#$HERE/../../luna-mapster#" "$HERE/bookshop.yaml" > "$WORK/pack/bookshop.yaml"
# The stock spec: the same file without the packs: entry (the four lines from 'packs:' to the option).
python3 -I - "$HERE/bookshop.yaml" "$WORK/stock/bookshop.yaml" <<'PY'
import re, sys
text = open(sys.argv[1]).read()
stock, count = re.subn(r"^packs:\n(?:[ \t].*\n)+", "", text, flags=re.M)
assert count == 1, "packs: entry not found"
open(sys.argv[2], "w").write(stock)
PY
grep -q '^packs:' "$WORK/stock/bookshop.yaml" && fail "the stock spec still has packs:"
"${LUNA[@]}" apply "$WORK/pack/bookshop.yaml" | tail -n 2
"${LUNA[@]}" apply "$WORK/stock/bookshop.yaml" | tail -n 2
PACK_SLN="$WORK/pack/Bookshop"
STOCK_SLN="$WORK/stock/Bookshop"
grep -q 'Adapt<CreateBookCommand>' "$PACK_SLN/src/Bookshop.Application/Features/Books/CreateBook/CreateBookMappings.cs" \
  || fail "the pack's mappings were not generated"
grep -q 'Mapster' -r "$STOCK_SLN/src" && fail "the stock solution mentions Mapster"

step "Write the bespoke handler bodies (the same code in both)"
python3 -I "$HERE/fill_handlers.py" "$PACK_SLN"
python3 -I "$HERE/fill_handlers.py" "$STOCK_SLN"

step "Build and test both"
for sln in "$PACK_SLN" "$STOCK_SLN"; do
  dotnet build "$sln" -nologo 2>&1 | tee "$sln.build.log" | grep -E "Warn|Error|error" || true
  grep -q " 0 Error(s)" "$sln.build.log" || fail "build failed: $sln"
  grep -q " 0 Warning(s)" "$sln.build.log" || fail "build has warnings: $sln"
  dotnet test "$sln" --no-build -nologo 2>&1 | tee "$sln.test.log" | grep -E "Passed!|Failed!" || true
  grep -q "Failed!" "$sln.test.log" && fail "tests failed: $sln"
done
grep -q "Bookshop.Api.Tests.dll" "$PACK_SLN.test.log" || fail "Api tests did not run"

step "Start PostgreSQL ($PG_CONTAINER on port $PG_PORT) and migrate both databases"
docker rm -f "$PG_CONTAINER" >/dev/null 2>&1 || true
docker run -d --name "$PG_CONTAINER" -e POSTGRES_PASSWORD=postgres -p "$PG_PORT:5432" postgres:17 >/dev/null
for _ in $(seq 1 60); do
  docker exec "$PG_CONTAINER" pg_isready -U postgres >/dev/null 2>&1 && break
  sleep 1
done
sleep 2
cs() { echo "Host=127.0.0.1;Port=$PG_PORT;Database=$1;Username=postgres;Password=postgres"; }
ConnectionStrings__Default="$(cs bookshop_pack)" dotnet run --no-build --project "$PACK_SLN/src/Bookshop.Migrations" | tail -n 2
ConnectionStrings__Default="$(cs bookshop_stock)" dotnet run --no-build --project "$STOCK_SLN/src/Bookshop.Migrations" | tail -n 2

start_api() { # solution port database log
  # EF Core's SQL goes to the log (the key has dots, so it is set through env).
  env "ConnectionStrings__Default=$(cs "$3")" \
      "Serilog__MinimumLevel__Override__Microsoft.EntityFrameworkCore.Database.Command=Information" \
    dotnet run --no-build --project "$1/src/Bookshop.Api" --urls "http://127.0.0.1:$2" > "$4" 2>&1 &
  PIDS+=($!)
}
wait_for() { # port log
  for _ in $(seq 1 60); do
    curl -sf --noproxy '*' "http://127.0.0.1:$1/health" >/dev/null 2>&1 && return 0
    sleep 1
  done
  cat "$2"; fail "the API on port $1 did not start"
}

step "Start both APIs (pack: $API_PORT, stock: $STOCK_PORT)"
start_api "$PACK_SLN" "$API_PORT" bookshop_pack "$WORK/api-pack.log"
start_api "$STOCK_SLN" "$STOCK_PORT" bookshop_stock "$WORK/api-stock.log"
wait_for "$API_PORT" "$WORK/api-pack.log"
wait_for "$STOCK_PORT" "$WORK/api-stock.log"

# call <out> <base> <step> <method> <path> [json body]: records one exchange as a line of <out>.
call() {
  local out=$1 base=$2 name=$3 method=$4 path=$5 body=${6:-}
  local args=(-s --noproxy '*' -o "$WORK/body" -D "$WORK/headers" -w '%{http_code}' -X "$method" "$base$path")
  [[ -n $body ]] && args+=(-H 'Content-Type: application/json' --data "$body")
  STATUS=$(curl "${args[@]}")
  local location type
  location=$(grep -i '^location:' "$WORK/headers" | cut -d' ' -f2- | tr -d '\r' || true)
  type=$(grep -i '^content-type:' "$WORK/headers" | cut -d' ' -f2- | tr -d '\r' || true)
  jq -Rsc --arg step "$name" --argjson status "$STATUS" --arg location "$location" --arg type "$type" \
    '{step: $step, status: $status, location: $location, contentType: $type, body: .}' "$WORK/body" >> "$out"
}
expect() { [[ $STATUS == "$1" ]] || fail "$2: expected $1, got $STATUS: $(cat "$WORK/body")"; }
id() { jq -r '.payload.id' "$WORK/body"; }

exercise() { # base out
  local base=$1 out=$2
  : > "$out"
  call "$out" "$base" "create author 1" POST /api/v1/authors '{"fullName":"Ada Wren","country":"NZ","bornOn":"1971-04-02","signedAt":"2019-03-01T09:30:00Z"}'
  expect 201 "create author 1"; local a1; a1=$(id)
  call "$out" "$base" "create author 2 (nulls)" POST /api/v1/authors '{"fullName":"Tomas Reyes","country":null,"bornOn":null,"signedAt":"2021-11-20T14:05:10.25Z"}'
  expect 201 "create author 2"; local a2; a2=$(id)
  call "$out" "$base" "get author 1" GET "/api/v1/authors/$a1"; expect 200 "get author 1"
  call "$out" "$base" "update author 1" PUT "/api/v1/authors/$a1" '{"fullName":"Ada Wren-Hale","country":"AU","bornOn":"1971-04-02","signedAt":"2019-03-01T09:30:00Z"}'
  expect 200 "update author 1"
  call "$out" "$base" "get author 1 after update" GET "/api/v1/authors/$a1"; expect 200 "get author 1 after update"
  call "$out" "$base" "list authors" GET "/api/v1/authors?page=1&pageSize=10"; expect 200 "list authors"

  call "$out" "$base" "create book 1" POST /api/v1/books "{\"title\":\"Patterns at Dawn\",\"isbn\":\"9780000000011\",\"authorId\":\"$a1\",\"priceCents\":4599,\"pages\":352,\"rating\":4.50,\"weightKg\":0.68,\"publishedOn\":\"2019-09-13\",\"audioLength\":null,\"format\":\"Hardcover\"}"
  expect 201 "create book 1"; local b1; b1=$(id)
  call "$out" "$base" "create book 2" POST /api/v1/books "{\"title\":\"The Quiet Compiler\",\"isbn\":\"9780000000028\",\"authorId\":\"$a2\",\"priceCents\":2999,\"pages\":464,\"rating\":null,\"weightKg\":0.75,\"publishedOn\":\"2008-08-01\",\"audioLength\":\"11:30:00\",\"inPrint\":true,\"format\":\"Paperback\"}"
  expect 201 "create book 2"; local b2; b2=$(id)
  call "$out" "$base" "create book 3" POST /api/v1/books "{\"title\":\"Refactoring Rivers\",\"isbn\":\"9780000000035\",\"authorId\":\"$a1\",\"priceCents\":2799,\"pages\":448,\"rating\":4.75,\"weightKg\":null,\"publishedOn\":\"2018-11-19\",\"audioLength\":\"1.02:15:30\",\"format\":\"Paperback\"}"
  expect 201 "create book 3"
  call "$out" "$base" "get book 1" GET "/api/v1/books/$b1"; expect 200 "get book 1"
  call "$out" "$base" "list books" GET "/api/v1/books?page=1&pageSize=10"; expect 200 "list books"
  call "$out" "$base" "list books of author 1" GET "/api/v1/books?authorId=$a1"; expect 200 "list books of author 1"
  call "$out" "$base" "update book 2" PUT "/api/v1/books/$b2" "{\"title\":\"The Quiet Compiler (2nd printing)\",\"isbn\":\"9780000000028\",\"authorId\":\"$a2\",\"priceCents\":2499,\"pages\":470,\"rating\":3.9,\"weightKg\":0.74,\"publishedOn\":\"2009-02-01\",\"audioLength\":\"11:45:00\",\"inPrint\":true,\"format\":\"Paperback\"}"
  expect 200 "update book 2"
  call "$out" "$base" "get book 2 after update" GET "/api/v1/books/$b2"; expect 200 "get book 2 after update"
  call "$out" "$base" "discontinue book 1" PUT "/api/v1/books/$b1/discontinue-book" '{"reason":"Out of print"}'
  expect 200 "discontinue book 1"
  call "$out" "$base" "get book 1 after discontinue" GET "/api/v1/books/$b1"; expect 200 "get book 1 after discontinue"
  call "$out" "$base" "quote an order" POST /api/v1/books/quote-order "{\"bookId\":\"$b2\",\"quantity\":3}"
  expect 200 "quote an order"
  call "$out" "$base" "search paperbacks up to 3000" GET "/api/v1/books/search-books?format=Paperback&maxPriceCents=3000"
  expect 200 "search books"

  call "$out" "$base" "create branch" POST /api/v1/branches '{"name":"Rosebank","opensAt":"08:30:00","closesAt":"17:00:00"}'
  expect 201 "create branch"; local r1; r1=$(id)
  call "$out" "$base" "update branch" PUT "/api/v1/branches/$r1" '{"name":"Rosebank Mall","opensAt":"09:00:00","closesAt":"18:30:15","status":"Refurbishing"}'
  expect 200 "update branch"
  call "$out" "$base" "get branch" GET "/api/v1/branches/$r1"; expect 200 "get branch"
  call "$out" "$base" "list branches" GET "/api/v1/branches"; expect 200 "list branches"

  call "$out" "$base" "missing book" GET /api/v1/books/00000000-0000-0000-0000-000000000001; expect 404 "missing book"
  call "$out" "$base" "invalid price" POST /api/v1/books "{\"title\":\"Free\",\"isbn\":\"9780000000042\",\"authorId\":\"$a1\",\"priceCents\":0,\"pages\":1,\"publishedOn\":\"2020-01-01\",\"format\":\"Ebook\"}"
  expect 400 "invalid price"
  call "$out" "$base" "unknown format" POST /api/v1/books "{\"title\":\"Odd\",\"isbn\":\"9780000000059\",\"authorId\":\"$a1\",\"priceCents\":100,\"pages\":1,\"publishedOn\":\"2020-01-01\",\"format\":\"Scroll\"}"
  expect 400 "unknown format"
  call "$out" "$base" "duplicate isbn" POST /api/v1/books "{\"title\":\"Copy\",\"isbn\":\"9780000000035\",\"authorId\":\"$a1\",\"priceCents\":100,\"pages\":1,\"publishedOn\":\"2020-01-01\",\"format\":\"Ebook\"}"
  expect 409 "duplicate isbn"
}

step "Send the same requests to both"
exercise "http://127.0.0.1:$API_PORT" "$WORK/pack.jsonl"
exercise "http://127.0.0.1:$STOCK_PORT" "$WORK/stock.jsonl"
echo "  $(wc -l < "$WORK/pack.jsonl") exchanges each"

step "Check what the API with the pack answered"
body() { jq -r --arg s "$1" 'select(.step == $s) | .body' "$WORK/pack.jsonl"; }
check() { # description jq-filter step
  [[ $(body "$3" | jq -r "$2") == "true" ]] || fail "$1: $(body "$3")"
  echo "  ok: $1"
}
check "get book 1 maps every field" '.payload | .title == "Patterns at Dawn" and .priceCents == 4599 and .rating == 4.50 and .weightKg == 0.68 and .publishedOn == "2019-09-13" and .audioLength == null and .inPrint == true and .format == "Hardcover" and .discontinuedAt == null' "get book 1"
check "update author maps request -> command with the route id" '.payload | .fullName == "Ada Wren-Hale" and .country == "AU"' "get author 1 after update"
check "author 2 keeps its nulls" '.payload.items | map(select(.fullName == "Tomas Reyes"))[0] | .country == null and .bornOn == null' "list authors"
check "book 2 update round-trips TimeSpan and decimal" '.payload | .audioLength == "11:45:00" and .rating == 3.9 and .priceCents == 2499' "get book 2 after update"
check "discontinue returns From(entity)" '.payload | .inPrint == false and .discontinuedAt != null and .title == "Patterns at Dawn"' "discontinue book 1"
check "quote order maps request -> command -> result -> response" '.payload | .quantity == 3 and .unitPriceCents == 2499 and .totalCents == 7497' "quote an order"
check "search runs the Mapster projection, filtered and ordered" '.payload | map(.title) == ["Refactoring Rivers", "The Quiet Compiler (2nd printing)"] and .[0].audioLength == "1.02:15:30"' "search paperbacks up to 3000"
check "paged list" '.payload | .totalCount == 3 and (.items | length) == 3 and .page == 1' "list books"
check "branch TimeOnly and enum" '.payload | .opensAt == "09:00:00" and .closesAt == "18:30:15" and .status == "Refurbishing"' "get branch"

step "Compare with the stock API, byte for byte"
python3 -I "$HERE/compare.py" "$WORK/pack.jsonl" "$WORK/stock.jsonl"

step "The SQL of SearchBooks with the Mapster projection"
sleep 1
SQL=$(python3 -I - "$WORK/api-pack.log" <<'PY'
import re, sys
text = open(sys.argv[1], encoding="utf-8", errors="replace").read()
# EF Core logs each command as 'Executed DbCommand (...) [...] <sql>' up to the next log line.
commands = re.findall(r"Executed DbCommand.*?\n(SELECT.*?)(?=\n\[\d|\Z)", text, re.S)
search = [c for c in commands if 'ORDER BY b."Title"' in c]
print(search[-1] if search else "")
PY
)
[[ -n $SQL ]] || { tail -n 40 "$WORK/api-pack.log"; fail "no SearchBooks SQL in the log"; }
echo "$SQL"
grep -q 'WHERE b."Format" = ' <<< "$SQL" || fail "the filter did not run in the database"
grep -q '"CreatedAt"' <<< "$SQL" && fail "the projection read the whole entity (client evaluation)"
echo "  ok: translated by EF Core; only the result's columns are read"

step "A broken mapping fails dotnet test and the app's startup"
for pid in "${PIDS[@]}"; do kill "$pid" 2>/dev/null || true; done
PIDS=()
RULES="$PACK_SLN/src/Bookshop.Application/Common/Mapping/MappingRules.cs"
cp "$RULES" "$WORK/MappingRules.cs.keep"
python3 -I - "$RULES" <<'PY'
import sys
path = sys.argv[1]
text = open(path).read()
# A response with members its source doesn't have: Mapster refuses to compile the pair.
broken = text.replace("    public static void Apply(TypeAdapterConfig config)\n    {\n",
    "    public static void Apply(TypeAdapterConfig config)\n    {\n"
    "        config.NewConfig<global::Bookshop.Application.Features.Branches.CreateBranch.Contracts.CreateBranchRequest,"
    " global::Bookshop.Application.Features.Books.GetBookById.Contracts.GetBookByIdResponse>();\n", 1)
assert broken != text, "MappingRules.Apply not found"
open(path, "w").write(broken)
PY
dotnet build "$PACK_SLN" -nologo > "$WORK/broken.build.log" 2>&1 || fail "the broken mapping should still compile"
if dotnet test "$PACK_SLN/tests/Bookshop.Api.Tests" --no-build -nologo --filter MappingConfigTests > "$WORK/broken.test.log" 2>&1; then
  fail "MappingConfigTests passed with a broken mapping"
fi
grep -m1 -E "CompileException|Error while compiling" "$WORK/broken.test.log" | sed 's/^ */  test: /'
ConnectionStrings__Default="$(cs bookshop_pack)" timeout 60 \
  dotnet run --no-build --project "$PACK_SLN/src/Bookshop.Api" --urls "http://127.0.0.1:$API_PORT" > "$WORK/broken.api.log" 2>&1 \
  && fail "the API started with a broken mapping"
grep -q "Error while compiling" "$WORK/broken.api.log" || { tail -n 20 "$WORK/broken.api.log"; fail "the API did not stop on the mapping error"; }
grep -m1 "Error while compiling" -A2 "$WORK/broken.api.log" | sed 's/^/  startup: /'
cp "$WORK/MappingRules.cs.keep" "$RULES"

step "Other adapters, architectures, API styles and options: apply, build (no new warnings), test"
# variant <name> <spec line> <its replacement>: applies the changed spec with and without the pack,
# builds both and compares their warnings, and runs the tests of the one with the pack.
warnings() { grep -oE "^ +[0-9]+ Warning\(s\)" "$1" | grep -oE "[0-9]+"; }
variant() {
  local name=$1 dir="$WORK/variants/$1"
  mkdir -p "$dir/pack" "$dir/stock"
  python3 -I - "$WORK/pack/bookshop.yaml" "$dir/pack/bookshop.yaml" "$2" "$3" <<'PY'
import sys
source, target, line, replacement = sys.argv[1:]
text = open(source).read()
assert line in text, f"{line!r} not in the spec"
open(target, "w").write(text.replace(line, replacement.replace("\\n", "\n"), 1))
PY
  python3 -I - "$dir/pack/bookshop.yaml" "$dir/stock/bookshop.yaml" <<'PY'
import re, sys
text = open(sys.argv[1]).read()
open(sys.argv[2], "w").write(re.sub(r"^packs:\n(?:[ \t].*\n)+", "", text, flags=re.M))
PY
  "${LUNA[@]}" apply "$dir/pack/bookshop.yaml" --no-format > "$dir/pack.apply.log" 2>&1 || { cat "$dir/pack.apply.log"; fail "$name: apply"; }
  "${LUNA[@]}" apply "$dir/stock/bookshop.yaml" --no-format > "$dir/stock.apply.log" 2>&1 || { cat "$dir/stock.apply.log"; fail "$name: apply (stock)"; }
  dotnet build "$dir/pack/Bookshop" -nologo > "$dir/pack.build.log" 2>&1 || { grep -E "error" "$dir/pack.build.log" | head; fail "$name: build"; }
  dotnet build "$dir/stock/Bookshop" -nologo > "$dir/stock.build.log" 2>&1 || fail "$name: build (stock)"
  local mine theirs
  mine=$(warnings "$dir/pack.build.log"); theirs=$(warnings "$dir/stock.build.log")
  [[ $mine == "$theirs" ]] || { grep warning "$dir/pack.build.log" | sort -u; fail "$name: $mine warnings with the pack, $theirs without"; }
  dotnet test "$dir/pack/Bookshop" --no-build -nologo > "$dir/pack.test.log" 2>&1 || { grep -E "Failed|error" "$dir/pack.test.log" | head; fail "$name: tests"; }
  grep -q "MappingConfig" -r "$dir/pack/Bookshop/tests" || fail "$name: no MappingConfigTests"
  printf '  ok: %-40s build: %s warnings (stock: %s), tests: %s\n' "$name" "$mine" "$theirs" \
    "$(grep -E "Passed!|Failed!" "$dir/pack.test.log" | grep -oE "Passed: +[0-9]+" | grep -oE "[0-9]+" | paste -sd+ | bc) passed"
}
variant wolverine                      "adapter: mediator" "adapter: wolverine"
variant vertical-slice                 "adapter: mediator" "adapter: mediator\narchitecture: vertical-slice"
variant controllers                    "adapter: mediator" "adapter: mediator\napiStyle: controllers"
variant wolverine-vertical-controllers "adapter: mediator" "adapter: wolverine\narchitecture: vertical-slice\napiStyle: controllers"
variant projection-stock               "projection: mapster" "projection: stock"
variant in-memory                      "persistence: efcore-postgres" "persistence: in-memory"
grep -q "entity => new SearchBooksResult(" "$WORK/variants/projection-stock/pack/Bookshop/src/Bookshop.Application/Features/Books/SearchBooks/SearchBooksResult.cs" \
  || fail "projection: stock did not keep the hand-written projection"

printf '\nPASS: luna-mapster maps the bookshop API exactly as the stock mapping does, and checks it at startup.\n'
