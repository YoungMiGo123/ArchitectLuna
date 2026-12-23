#!/usr/bin/env bash
LUNA_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"   # the ArchitectLuna repo; build it first: dotnet build ArchitectLuna.slnx
# Proves the life of a pack, as a team runs it (docs/packs.md, "The life of a pack"):
#   1. the pack lives in its own repository, outside any service: build and test it (packs check)
#   2. version 1.0.0: pack it as a NuGet package and publish it to a feed (a folder feed here;
#      'dotnet nuget push' works the same way to Azure Artifacts, GitHub Packages or nuget.org)
#   3. a separate service imports it by version range (1.*) and generates: the lock pins 1.0.0
#   4. the team changes the pack: packs check --previous says a new spec key needs 1.1.0, so 1.0.1 is refused
#   5. 1.1.0 is published; the service's apply stays on 1.0.0 (apply --locked passes, nothing changes)
#   6. packs update moves the service to 1.1.0 on purpose; the next apply uses it
# Exits non-zero on the first failed check.
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LUNA="${LUNA:-dotnet $LUNA_REPO/src/ArchitectLuna.Cli/bin/Debug/net10.0/architect-luna.dll}"
WORK="${WORK:-/tmp/luna-lifecycle}"
export ARCHITECT_LUNA_PACK_CACHE="$WORK/cache"   # a clean pack cache, so every fetch is real

step() { printf '\n=== %s\n' "$*"; }
pass() { printf '  ok   %s\n' "$*"; }
fail() { printf '  FAIL %s\n' "$*"; exit 1; }

rm -rf "$WORK" && mkdir -p "$WORK/feed"
step "1. the pack in its own repository: build and test it"
cp -r "$LUNA_REPO/packs/luna-chain" "$WORK/acme-patterns"
mkdir -p "$WORK/acme-patterns-fixtures"
sed "s#source: ../../luna-chain#source: ../acme-patterns#" "$LUNA_REPO/packs/samples/luna-chain/lending.yaml" > "$WORK/acme-patterns-fixtures/lending.yaml"
(cd "$WORK/acme-patterns" && git init -q && git add -A && git -c user.email=t@t -c user.name=t commit -qm "luna-chain 1.0.0" && git tag v1.0.0)
$LUNA packs check "$WORK/acme-patterns" --spec "$WORK/acme-patterns-fixtures/lending.yaml"

step "2. publish 1.0.0 to the feed"
$LUNA packs pack "$WORK/acme-patterns" --format nupkg --output "$WORK/dist" | head -2
dotnet nuget push "$WORK/dist/luna-chain.1.0.0.nupkg" --source "$WORK/feed" | tail -1

step "3. a separate service imports luna-chain 1.* and generates"
mkdir -p "$WORK/service"
python3 - "$LUNA_REPO/packs/samples/luna-chain/lending.yaml" "$WORK/service/lending.yaml" "$WORK/feed" <<'PY'
import sys
src, dst, feed = sys.argv[1:]
text = open(src).read().replace("  - source: ../../luna-chain\n", f"  - source: nuget:luna-chain\n    version: 1.*\n    feed: {feed}\n")
open(dst, "w").write(text)
PY
(cd "$WORK/service" && $LUNA apply lending.yaml --no-format) | grep -E "Packs:|luna-chain" | head -3
lock="$WORK/service/Lending/.architect/packs.lock"
grep -q '"version": "1.0.0"' "$lock" && pass "the lock pins luna-chain 1.0.0" || { cat "$lock"; fail "lock"; }
(cd "$WORK/service/Lending" && dotnet build -warnaserror -v q -nologo) | tail -1

step "4. change the pack: version rules"
python3 - "$WORK/acme-patterns" <<'PY'
import sys, re, pathlib
pack = pathlib.Path(sys.argv[1])
manifest = (pack / "pack.yaml").read_text()
# A new spec key: a description for the chain, written into the chain's doc comment.
manifest = manifest.replace('''      description: The operation's links, in the order they run before its handler.
''', '''      description: The operation's links, in the order they run before its handler.
    purpose:
      on: [command, query]
      schema: "#/$defs/purpose"
      description: One line on what the chain guards, written into its doc comment.
''')
manifest = manifest.replace("version: 1.0.0", "version: 1.0.1")
(pack / "pack.yaml").write_text(manifest)
schema = (pack / "schema/elements.schema.json").read_text()
schema = schema.replace('"chain": {', '"purpose": { "type": "string", "minLength": 1, "maxLength": 200 },\n    "chain": {', 1)
(pack / "schema/elements.schema.json").write_text(schema)
chain = (pack / "templates/operation-chain.cs.sbn").read_text()
chain = chain.replace("/// The handler runs it before its body.", "{{ if ext op \"luna-chain/purpose\" }}/// It guards: {{ ext op \"luna-chain/purpose\" }}.\n{{ end }}/// The handler runs it before its body.")
(pack / "templates/operation-chain.cs.sbn").write_text(chain)
PY
if $LUNA packs check "$WORK/acme-patterns" --previous nuget:luna-chain@1.0.0 --feed "$WORK/feed" > "$WORK/check-1.0.1.log" 2>&1; then
  cat "$WORK/check-1.0.1.log"; fail "1.0.1 should be refused: a new key is a minor change"
fi
grep -E "minor change|too low" "$WORK/check-1.0.1.log" | sed 's/^/  /'
pass "1.0.1 refused: a new spec key needs 1.1.0"
sed -i 's/^version: 1.0.1/version: 1.1.0/' "$WORK/acme-patterns/pack.yaml"
$LUNA packs check "$WORK/acme-patterns" --previous nuget:luna-chain@1.0.0 --feed "$WORK/feed" --spec "$WORK/acme-patterns-fixtures/lending.yaml"
(cd "$WORK/acme-patterns" && git -c user.email=t@t -c user.name=t commit -qam "luna-chain 1.1.0: purpose key" && git tag v1.1.0)

step "5. publish 1.1.0: the service stays on 1.0.0 until it updates"
$LUNA packs pack "$WORK/acme-patterns" --format nupkg --output "$WORK/dist" | head -1
dotnet nuget push "$WORK/dist/luna-chain.1.1.0.nupkg" --source "$WORK/feed" | tail -1
before=$(sha256sum "$WORK/service/Lending/src/Lending.Application/Features/Loans/ApproveLoan/ApproveLoanChain.cs" | cut -c1-16)
(cd "$WORK/service" && $LUNA apply lending.yaml --locked --no-format) | tail -2
grep -q '"version": "1.0.0"' "$lock" && pass "apply --locked: still 1.0.0, although 1.1.0 is on the feed" || fail "the lock moved"
after=$(sha256sum "$WORK/service/Lending/src/Lending.Application/Features/Loans/ApproveLoan/ApproveLoanChain.cs" | cut -c1-16)
[[ "$before" == "$after" ]] && pass "generated code unchanged" || fail "generated code changed without an update"
sed -i 's/^        luna-chain\/chain: \[CheckCreditLimit/        luna-chain\/purpose: who may approve a loan\n        luna-chain\/chain: [CheckCreditLimit/' "$WORK/service/lending.yaml"
if (cd "$WORK/service" && $LUNA validate lending.yaml) > "$WORK/validate-purpose.log" 2>&1; then fail "1.0.0 doesn't have luna-chain/purpose"; fi
grep -E "has no key" "$WORK/validate-purpose.log" | sed 's/^/  /'
pass "the new key isn't usable before the update"

step "6. packs update: move to 1.1.0 on purpose"
(cd "$WORK/service/Lending" && $LUNA packs update luna-chain) | tail -3
grep -q '"version": "1.1.0"' "$lock" && pass "the lock now pins 1.1.0" || { cat "$lock"; fail "update"; }
(cd "$WORK/service" && $LUNA apply lending.yaml --no-format) | grep -E "luna-chain|changed" | head -4
grep -q "It guards: who may approve a loan." "$WORK/service/Lending/src/Lending.Application/Features/Loans/ApproveLoan/ApproveLoanChain.cs" && pass "1.1.0's new key generates" || fail "1.1.0 not used"
(cd "$WORK/service/Lending" && dotnet build -warnaserror -v q -nologo) | tail -1

printf '\nThe pack lifecycle works end to end.\n'
