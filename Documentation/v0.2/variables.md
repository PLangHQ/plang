# Variables & Variables

Variable storage using `Data` entries with type metadata, dot-notation path resolution, and system variables.

## Variables

`app.variable.@this` — `ConcurrentDictionary<string, Data>` under the hood.

### API Surface

```csharp
public class @this   // app.variable.@this
{
    // Core operations
    Data Set(Data value)                                  // Stores Data under value.Name
    Data Set(string name, object? value, Type? type = null)  // Wraps non-Data values
    Data Get(string name)                                 // Get Data by name (dot-notation path support)
    T? Get<T>(string name)                                // Get typed value
    bool Contains(string name)
    bool Remove(string name)                              // Fires OnDelete on the removed Data
    void Clear()                                          // Drops non-system variables

    // Enumeration
    IEnumerable<string> GetNames()
    IEnumerable<KeyValuePair<string, Data>> GetAll()

    // Cloning + snapshots
    @this Clone()
    HashSet<string> Save()
    void Restore(HashSet<string> snapshot)

    // Conversion / diagnostics
    Dictionary<string, object?> ToDictionary(bool includeSystem = false)
    Dictionary<string, object?> Snapshot()                // for assertion/error diagnostics
    string Resolve(string input, bool skipInfrastructure = false)
}
```

### Behavior & Rules

- Variable names are **case-insensitive**
- Thread-safe via `ConcurrentDictionary`
- `Set(Data)` aliases the Data under its `Name`. The dictionary key is the source of truth for lookups; `Data.Name` stays advisory.
- `Set(name, value, type)` for a non-Data value updates the existing Data in-place (so readers holding the prev reference see the new value); when no entry exists yet, a fresh Data is constructed and stored.
- On replacement of an existing Data binding: **event subscribers (`OnCreate`/`OnChange`/`OnDelete`) follow the name** — the new Data aliases the prev binding's event-list refs so `--debug.setting={"variables":[...]}` watches see every assignment, not just the first. **`Properties` stay with the Data instance** — they're result metadata, not binding metadata.
- `variable.set` is the sole binding-mint site for user-visible variables; it owns type inference (`MintTyped` picks the concrete `Data<T>` for the runtime type) and snapshot-clones mutable refs (List, Dict) so source/target don't alias.
- **Born-typed variable decline.** `app.variable.@this` now implements `ICreate<@this>`. Its `Create(value, asking)` method is a pass-through only: if the incoming value already is a `variable.@this`, it returns it; otherwise it calls `asking.Fail("CreateDeclined", 400)` and returns null. A variable NAMES a slot — it is born at the wire boundary when a `type:variable` param is read. You cannot construct a variable by handing it a value of another type. Concretely: if PLang code tries to write a `number` or `text` into a `variable`-typed parameter, the step fails with a clear error. The correct pattern is `declare 'type:variable'` in the action catalog entry so the source generator routes the raw name through `Variable.Resolve` at the wire boundary rather than through `Create`.
- `Get(name)` supports dot-notation paths (e.g., `"user.address.city"`) and bracket indices with variables (`addresses[idx].street`) — splits on first separator and delegates to `Data.GetChild()`
- `Remove(name)` fires `OnDelete` on the removed Data so subscribers (e.g. `event=ondelete` debug watches) see the deletion.
- `Clone()` deep-clones each Data so mutations in the clone do not affect the original.
- `ToDictionary(includeSystem)` returns `Dictionary<string, object?>` of variable values (excludes `!`-prefixed by default).
- `Snapshot()` is for failure diagnostics — excludes infrastructure (`!`-prefixed), dynamic system vars (`Now`/`NowUtc`/`GUID`), and `SettingsVariable`.

### A variable never set

A step that reads a variable that was never set stops with `VariableNotFound` (404), whatever kind of step it is: `run git push %branch%` never runs a plain `git`. Writing a variable, listening to it (`on.event`'s `Event`) and asking whether it exists (`variable.exists`) name it without reading it. The developer's side is `doc/variables.md`.

**Who asks.** The variable answers whether it is there and, if not, why (`variable.Missing`, `type/item/variable/this.cs`). Three callers:

- the action's dispatch, just before the handler starts (`action.Missing`, `goal/step/action/this.cs`): every variable the step's options name, except an option that takes a name (`property.IsName`). No option is opened. A held action (a body, a recovery, a callback) is asked when it runs.
- a clause's event, before its moment (`event/clause/this.cs`), since a clause never passes the dispatch.
- an action that reads a variable by its name: `variable.Use` and `Change` ask, and `variable.get` asks before it reads.

**How much of the name is asked.** One of the program's variables, and an answer a run binds (`%!data%`), by its root name in the memory: `%user.phone%` and `%nme.trim()%` ask about `%user%` and `%nme%`, and nothing is read or called. The variables inside a name (`%items[i]%`, a method's arguments) are asked the same way. A name of plang's own (`%!app.…%`) by its whole path, except one that calls a method or runs a goal, which is left to the action so it happens once. A name that is there and holds null is set.

**Writes.** A write further in (`set %x.a% = 1`) on a variable that holds nothing makes the dict with the write already in it, and stores it whole: a write that fails stores nothing. A `!` property written straight on the root (`set %x!format% = 1`) goes on the binding, which must be there: on a variable never set it is `VariableNotFound`. `add` and a member write are refused (`VariableNotWritable`) on a name plang answers itself (`%Now%`, `%GUID%`, `%Identity%`) and into what it answers for a `!` name with nothing there (`%!error.x%` with no error). `set %Now% = …` binds the program's own.

### System Variables

A name the memory holds nothing for is asked of the system's variables (`type/item/variable/list/system/`): a new Data at each read, never held. A `set` of the same name shadows one.

| Variable | Description | Returns |
|----------|-------------|---------|
| `Now` | Current local time | `DateTimeOffset.Now` |
| `NowUtc` | Current UTC time | `DateTimeOffset.UtcNow` |
| `GUID` | New unique identifier | `Guid.NewGuid()` |
| `MyIdentity` | The app's identity, its System actor's | an identity |
| `Identity` | The identity the asker's actor acts for (none for a user) | an identity |
| `!app`, `!context` | The asker's app and context | |

### Action Result Variable

Every action stores its result as `%!data%` on the context's Variables after execution. This is how data flows between actions in a step:

```plang
- read file 'config.json'         / result → %!data%
- set %config% = %!data%       / variable.set reads %!data% from previous action
```

The builder produces a `variable.set` action whenever a step needs to capture a result into a named variable. The `%!data%` variable is overwritten by each action, a `set` too, so it always holds the most recent result of the goal you're in. It is not one of the program's variables: each goal's frame keeps its own, and a snapshot never holds it (`goals-steps.md`, `snapshots.md`).

A `remove` takes a name from where a `set` of it lands: removing a goal's own argument leaves the caller's variable of that name, and the name is not set for the rest of that goal's run.

### Code Examples

```csharp
var memory = new Variables.@this();

// Set variables (raw values are wrapped into Data on the way in)
memory.Set("name", "John");
memory.Set("age", 30, Data.Type.Int);
memory.Set("scores", new List<int> { 85, 92, 78 });

// Set a Data instance directly — preserves identity (Properties + event subscribers)
memory.Set(new Data.@this<string>("greeting", "hi"));

// Get variables
var nameData = memory.Get("name");         // Data { Name = "name", Value = "John" }
var name = memory.Get<string>("name");     // "John"
// Dot-notation path resolution
memory.Set("user", new { Name = "John", Address = new { City = "NYC" } });
var city = memory.Get("user.Address.City");  // Data { Value = "NYC" }

// Check existence
if (memory.Contains("name"))
{
    // variable exists
}

// Remove (fires OnDelete on the removed Data)
memory.Remove("age");

// System variables (always available, a new Data at each read)
var now = memory.Get("Now");     // Value = DateTimeOffset.Now
var guid = memory.Get("GUID");   // Value = a new Guid each read

// Clone (deep)
var copy = memory.Clone();

// IVariablesAccessor — AsyncLocal-based accessor for implicit Variables threading
```

## Data (as Variable Container)

Each variable in Variables is stored as a `Data` object. See [Data](goal-result.md) for full documentation.

Key properties for variable use:
- `Name` — variable identifier (auto-cleaned of `%` markers)
- `Value` — the stored value
- `Type` — PLang type descriptor
- `Path` — parent-qualified path (e.g., `user.address.city`)
- `GetChild(path)` — navigate to nested properties
- `Clr<T>()` — extract typed CLR value from the underlying item (base throws; each type provides its backing via `ClrConvert`)

## Properties

`app.data.Properties : IDictionary<string, object?>` — a per-Data sidecar bag of primitive metadata. On the wire it lives in its own nested `properties` object (see `Documentation/Runtime2/data-spec.md` §15a).

```csharp
public sealed class Properties : IDictionary<string, object?>
{
    public object? this[string key] { get; set; }   // case-insensitive
    public void Add(string key, object? value);
    // … standard IDictionary surface
}
```

**Insertion gate.** Values must be wire-supported primitives — `string`, `bool`, `int`, `long`, `double`, `decimal`, `DateTime`, `byte[]`, `null`, or `IDictionary<string,object?>` / `IEnumerable<object?>` shapes built from those. Raw `Data` instances are rejected (Properties are metadata *about* the Data, not nested Datas with their own attestations). Unsupported shapes throw `ArgumentException`; the PLang surface (`variable.set`) wraps that as `InvalidVariableReference` 400.

### PLang access — `.` vs `!`

Two operators, two stores on the same Data. The Value-namespace and the Properties-namespace are distinct; the operator chooses which one the lookup goes through.

| Expression       | Reads                                          |
|------------------|------------------------------------------------|
| `%x.field%`      | `x.Value` navigation                           |
| `%x!key%`        | what plang says of `x`, else `x.Properties[key]` |
| `%x!key.path%`   | the same, then dot-navigate within             |

A `!` name reads what plang says first: Data's own members (`!type`, `!name`, `!success`), the value's facts (a file's `!path`, `!size`, `!kind`), then the facts of what the value came from. The first that holds something is the answer. Properties are what is about the value and stay in the app: neither signed nor sent, kept only in plang's own store, a saved run and a value closed with the app's own key (`%x.note%`, on the value, is what goes along). They answer only a name plang has nothing for: `%answer!cost%`, and `%run!error%` when the result has no error of its own (a program's error text). A raw value (read but not yet used) is opened only when that can answer: for a fact its declared type has (a dict's `!key`), and, where the type doesn't tell what is in it (`item`), only when no property has the name, so `%answer!cost%` opens nothing (`type/item/source.cs`, `Fact` and `Tells`; the lookup order is `variable/code/Property.cs`). A file's `%config!size%` is the file's size, before and after a use. `!signature` is never read from Properties, also when there is no signature. It is the signature the read checked; on a `file` or `url` nobody has used, asking decodes the content to answer it.

```plang
- llm system "you are a translator", user "%text%", write to %resp%
- log "translation: %resp.text%"           / Value.text
- log "tokens used:  %resp!TotalTokens%"   / Properties["TotalTokens"]
- log "model name:   %resp!Model%"         / Properties["Model"]
```

**Writing Properties.** `set %x!key% = value` writes through `variable.set` to `Properties[key]`. A name plang has an answer for (`set %config!path% = …`), and `!signature`, is refused with `VariableNotWritable`: it could never be read back. The write reads the variable's content first if nobody has, so what came with it is there, and it keeps the signatures, since it is under none of them (one made over a form that holds it, a store row's or a saved run's, goes). Content that can't be read is the write's error. A property a task sets on its caller's variable is on the task's own copy, and the caller doesn't see it. The value goes through the insertion gate above; supported primitives round-trip faithfully where they are kept (numbers may promote `int → long` via JSON; `string`/`bool`/`DateTime` survive intact).

**Malformed shapes.** These flag `Variable.IsMalformed` and surface `InvalidVariableReference` 400 before any property write:

- `%x!!cost%` — multi-bang in head
- `%x.y!cost%` — bang after dot/bracket
- `%!x!cost%` — leading-bang (infrastructure namespace) followed by a key

The leading-`!` shape `%!name%` (the infrastructure namespace: `%!data%`, `%!error%`) is positionally distinct from the mid-expression `!` and still parses as a single variable reference. The lexer disambiguates by position.

## Variable Syntax in PLang

In PLang, `%variable%` syntax maps to Variables lookups at runtime:

```plang
CreateUser
- set %name% to "John"
- set %age% to 30
- insert into users, name=%name%, age=%age%, write to %user%
- log "Created user %user.id%"
```

The Runtime resolves `%name%`, `%age%`, and `%user.id%` by calling `Variables.Get()` with dot-notation path navigation. The source generator emits a `partial class` extension on the action handler itself; `Resolve` works each parameter out as a `Data<T>` from `action[name].Data(context).As<T>()` (`PLang.Generators/Emission/Property/Data/this.cs:167`), and the `%var%` inside it is read when the handler asks for `Value()`. A plain `Data` slot is handed over as it is (`:149-157`), so the action works on the live variable.

## Relationships

- Stored in [PLangContext](contexts.md)
- Variables are [Data](goal-result.md) objects
- Used by [App](app.md) to store action return values
- Used by action handlers (e.g., `variable.set`) for variable operations
- Cloned for [CallStack](call-stack.md) change tracking when debugging
- Type metadata uses [Type](goal-result.md) and [TypeMapping](modules.md)
