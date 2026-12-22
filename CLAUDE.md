# CLAUDE.md

Read `AGENTS.md`: it is the single source of truth for this repo.

- **Using the tool** (build or change a solution from a spec): `AGENTS.md` Part 1, the
  `architect-luna` skill (`.claude/skills/architect-luna/`) and `architect-luna guide`.
- **Changing the tool** (project overview, build/test commands, invariants, feature workflow):
  `AGENTS.md` Part 2. For any non-trivial change, follow `docs/workflow/feature-workflow.md`:
  classify S/M/L, and for M/L produce a plan (L → a plan document in `docs/plans/`) **before**
  implementing. The `/feature` skill automates this end to end — prefer it for feature requests.
