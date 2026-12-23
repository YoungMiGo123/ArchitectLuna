#!/usr/bin/env bash
# Accepts an intended change to generated output: rewrites tests/golden/ from what the generator
# renders now (story 14.1). Review the diff of the .txt files before committing.
set -euo pipefail
cd "$(dirname "$0")/../.."
ARCHITECT_LUNA_UPDATE_GOLDEN=1 dotnet test tests/ArchitectLuna.Template.Tests --filter "FullyQualifiedName~GoldenCorpusTests" -v q
git status --short tests/golden
