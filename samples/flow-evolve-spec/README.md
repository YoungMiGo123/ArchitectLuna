# Flow: one spec file, changed and applied three times

How a solution grows with its spec: the first apply, an apply that changes nothing, custom code
inside a handler, a spec that grows, and a spec that shrinks (refused, then allowed with
`--allow-removals`, which backs up the edited handler).

[`recipe.sh`](recipe.sh) does it step by step; [`samples/regenerate.sh`](../regenerate.sh) runs it
in an empty folder. The three versions of the spec are in [`steps/`](steps/):

| Step | Spec | Change |
|---|---|---|
| 1 | [`1-first.yaml`](steps/1-first.yaml) | Events and Speakers, one entity each |
| 2 | [`2-grow.yaml`](steps/2-grow.yaml) | adds `Event.Capacity` (with a rule), a `Session` entity, a `ListUpcomingEvents` query and `Speaker.Email` |
| 3 | [`3-shrink.yaml`](steps/3-shrink.yaml) | drops the Speakers feature and `Session.SpeakerId` |

The recipe copies each version over `events.yaml` and applies it, as you would when editing one
file. Between steps 1 and 2 it adds one comment line inside the `CreateSpeaker` handler's protected
region, standing in for code you would write there. That line is the only text in this sample the
tool didn't write, and it's there to show what happens to your code.

[`EventsApi/`](../../generated-samples/EventsApi/) is the solution after step 3. Look at:

- `EventsApi/.architect/removed/src/EventsApi.Application/Features/Speakers/CreateSpeaker/CreateSpeakerHandler.cs`:
  the backup of the edited handler, made before the Speakers feature was deleted.
- `EventsApi/src/EventsApi.Application/Features/Events/`: Event and Session CRUD plus the query.
- `EventsApi/.architect/model.yaml`: the model `apply` built from the spec (internal; don't edit).

## What the tool printed

This is the real output of `recipe.sh` (the `===` lines are the recipe's own headings):

```
=== Step 1: first apply creates ./EventsApi
Generated 69 file(s) using the 'mediator' adapter (persistence: InMemory).
Created EventsApi at <folder>/EventsApi from events.yaml: 2 feature(s) and 2 entity(s) (adapter: mediator, 
persistence: in-memory, architecture: clean-architecture, api-style: minimal-api, framework: net10.0, solution format: 
slnx).
Next: dotnet build "<folder>/EventsApi" && dotnet test "<folder>/EventsApi"

=== Applying the same spec again changes nothing
Generated 69 file(s) using the 'mediator' adapter (persistence: InMemory).
EventsApi already matches events.yaml; regenerated with no model changes.
Next: dotnet build "<folder>/EventsApi" && dotnet test "<folder>/EventsApi"

=== Custom code: a line inside the CreateSpeaker handler's region

=== Step 2: the spec grows; the custom line is kept, and apply warns that the region is stale
Warning: these hand-edited regions were kept, but the generator's own code for them has changed since you edited them 
(for example a new field that your custom code doesn't handle yet). Review and merge by hand:
  - src/EventsApi.Application/Features/Speakers/CreateSpeaker/CreateSpeakerHandler.cs (region 'handler-body')
Generated 108 file(s) using the 'mediator' adapter (persistence: InMemory).
Updated EventsApi from events.yaml:
  added: field Events.Event.Capacity
  added: entity Events.Session
  added: query Events.ListUpcomingEvents
  added: field Speakers.Speaker.Email
To write by hand: 1 bespoke handler(s) start as stubs that throw NotImplementedException (answer 500) until you fill 
their 'handler-body' region: Events.ListUpcomingEvents.
Next: dotnet build "<folder>/EventsApi" && dotnet test "<folder>/EventsApi"

=== Step 3: the spec drops Speakers; apply refuses without --allow-removals
The spec removes these, which deletes their generated code. Nothing was changed. If you go ahead, files with
hand-edited code are copied to .architect/removed/ first:
  - field Events.Session.SpeakerId is no longer in the spec. Removing it takes it out of the entity, its requests,
responses and validation. Its data is only in memory, so it is gone when the app restarts. To allow it: --allow-removals
(CLI) or allowRemovals: true (MCP).
  - feature Speakers is no longer in the spec. Removing it deletes all its entities, commands, queries and endpoints. Its
data is only in memory, so it is gone when the app restarts. To allow it: --allow-removals (CLI) or allowRemovals: true
(MCP).

=== Step 3 again with --allow-removals: files go, the edited handler is backed up first
Removed 33 generated file(s) that are no longer in the model.
  - src/EventsApi.Application/Features/Speakers/CreateSpeaker/CreateSpeakerHandler.cs had hand-edited code; a copy was 
kept at .architect/removed/src/EventsApi.Application/Features/Speakers/CreateSpeaker/CreateSpeakerHandler.cs.
Generated 75 file(s) using the 'mediator' adapter (persistence: InMemory).
Updated EventsApi from events.yaml:
  removed: field Events.Session.SpeakerId
  removed: feature Speakers
To write by hand: 1 bespoke handler(s) start as stubs that throw NotImplementedException (answer 500) until you fill 
their 'handler-body' region: Events.ListUpcomingEvents.
Next: dotnet build "<folder>/EventsApi" && dotnet test "<folder>/EventsApi"
```

## Routes after step 3

```
GET    /api/v1/events
POST   /api/v1/events
GET    /api/v1/events/list-upcoming-events
GET    /api/v1/events/sessions
POST   /api/v1/events/sessions
DELETE /api/v1/events/sessions/{id}
GET    /api/v1/events/sessions/{id}
PUT    /api/v1/events/sessions/{id}
DELETE /api/v1/events/{id}
GET    /api/v1/events/{id}
PUT    /api/v1/events/{id}
```

## Try it yourself

```bash
mkdir /tmp/evolve && cp -r samples/flow-evolve-spec/steps /tmp/evolve/ && cd /tmp/evolve
cp steps/1-first.yaml events.yaml && architect-luna apply events.yaml
cp steps/2-grow.yaml events.yaml && architect-luna apply events.yaml
cp steps/3-shrink.yaml events.yaml && architect-luna apply events.yaml        # refused
architect-luna apply events.yaml --allow-removals
```

More in [workflows](../../docs/guide/workflows.md#change-the-spec-and-apply-again).
