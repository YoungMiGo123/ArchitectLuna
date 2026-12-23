# Story 14.11: Mapping as a choice

Status: done

## Acceptance Criteria

See this story in `../planning-artifacts/epics.md` (Epic 14). Met as a pack: no setting gives the stock mapping; `packs: [{ source: luna-mapster }]` maps through Mapster (overrides `shared/mappings` and `shared/record`, adds its package and registration).

## Dev Agent Record

### Completion Notes

`packs/luna-mapster`: same JSON as the stock mapping across 26 requests (create, get, list, update, bespoke operations, 404/400/409), a compiled config that fails startup and a generated test on a broken mapping; option `projection: mapster|stock`. Gap: CRUD GetById/GetAll bodies build results inline (plan 024, Outcome). There is no separate `mapping:` setting: the pack is the switch.

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Done as the luna-mapster pack (plan 024) |
