# docs: no-reflection

**Version:** v1.

**What this is:** an action's options are written into its class by the source generator instead of being found with reflection while a program runs.

**What was done:** The developer docs say that an action's options are written into its class by the source generator and asked once by the module's action; stale interface and catalog lines around it are corrected. Nothing changes for a plang developer, so no user docs or CHANGELOG entry.

- `Documentation/v0.2/architecture.md`: Modules section: registry and options, discovery, handler pattern, generator layout, property kinds, ICodeGenerated as it is
- `Documentation/v0.2/data-internals.md`: Reading parameters; ICodeGenerated.Property and SnapshotParams; Start() return types
- `Documentation/v0.2/type-system.md`: The module registry paragraph
- `Documentation/v0.2/build.md`: Where to check a handler is registered
- `Documentation/v0.2/good_to_know.md`: Index line: Start()
- `CLAUDE.md`: Lazy params: the class says its options; return types: action.Return

**Example:** `ICodeGenerated.Property => new() { new property { Name = "Name", Type = ... }, ... }`, asked by the module's action at the first need.
