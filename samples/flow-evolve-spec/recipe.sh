#!/usr/bin/env bash
# Flow sample: one spec file changing over time, applied again after each change.
# samples/regenerate.sh runs this in an empty folder with `architect-luna` on PATH.
# The spec you would edit is events.yaml; steps/ holds its three versions.
set -euo pipefail

say() { printf '\n=== %s\n' "$*"; }

say "Step 1: first apply creates ./EventsApi"
cp steps/1-first.yaml events.yaml
architect-luna apply events.yaml

say "Applying the same spec again changes nothing"
architect-luna apply events.yaml

# Your own code goes inside the // <architect:region ...> markers of a generated file. This one
# comment line stands in for real code you would write there; it is the only line in this
# sample's output that the tool did not write.
say "Custom code: a line inside the CreateSpeaker handler's region"
handler=EventsApi/src/EventsApi.Application/Features/Speakers/CreateSpeaker/CreateSpeakerHandler.cs
perl -0pi -e 's|(// <architect:region name="handler-body">)|$1\n        // CUSTOM: written by hand (recipe.sh) to show that code inside a region survives apply.|' "$handler"

say "Step 2: the spec grows; the custom line is kept, and apply warns that the region is stale"
cp steps/2-grow.yaml events.yaml
architect-luna apply events.yaml
grep -q "CUSTOM: written by hand" "$handler"

say "Step 3: the spec drops Speakers; apply refuses without --allow-removals"
cp steps/3-shrink.yaml events.yaml
if architect-luna apply events.yaml; then
  echo "expected apply to refuse removals without --allow-removals" >&2
  exit 1
fi

say "Step 3 again with --allow-removals: files go, the edited handler is backed up first"
architect-luna apply events.yaml --allow-removals
test -f "EventsApi/.architect/removed/src/EventsApi.Application/Features/Speakers/CreateSpeaker/CreateSpeakerHandler.cs"
