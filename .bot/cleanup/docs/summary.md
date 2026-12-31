# docs: cleanup

**Version:** v1.

**What this is:** two bugs (a cache or timeout bound on every action; counting in a step) and code nobody calls.

**What was done:** Docs say that a cache and a timeout belong to one attempt, how on.event holds them, which modules the decider's second stage asks, and no longer name the members the branch removes. One user-doc section: a cache bound on every run of an action.

- `Documentation/Runtime2/data-spec.md`
- `Documentation/v0.2/architecture.md`
- `Documentation/v0.2/bans.md`
- `Documentation/v0.2/build-checks.md`
- `Documentation/v0.2/data-generic-design.md`
- `Documentation/v0.2/data-internals.md`
- `Documentation/v0.2/events.md`
- `Documentation/v0.2/io-channels.md`
- `Documentation/v0.2/test-architecture.md`
- `Documentation/v0.2/trace.md`
- `Documentation/v0.2/variables.md`
- `doc/caching.md`

**Example:** `before each file.read, cache for 10 minutes`.
