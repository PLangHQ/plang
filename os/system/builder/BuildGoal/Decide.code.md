# Decide: the builder's decider step

## Purpose

`Decide` answers, for every step of one goal, **which actions the step may use**, before the LLM writes the step's code. It does this in two exchanges with the decider for the whole goal (a third only where a step's type leaves something to ask), not one LLM call per step. The answer lands on each step as its `Pick` (`step.Pick`), which the next stage (`Properties`) reads to know which actions to offer the LLM for that step.

The decider itself (`llm.decider`) is generic: it takes a state (text) and typed questions (a dict) and answers them. Everything goal-shaped is composed here: the templates write the words, and `build.pick` reads the numbers.

## Architecture

```
plang build
└─ os/system/builder/Build.goal → BuildGoal.goal → BuildGoal/Start.goal   (one .goal file)
   └─ Start.goal:33  Compile
      ├─ :35-37  cached or formal-only steps skip deciding
      ├─ :38     call Decide                    ← this goal
      ├─ :39     call Properties                (the LLM writes each step's actions in formal, offered what Pick allows)
      └─ :40     call Match → build.match       (each step reads its answer line)
```

Decide's steps (`Decide.goal`):

| line | step | what it does |
|---|---|---|
| 16 | `set %modules% = %!app.module.list%` | every module the app has, for the templates |
| 17 | `read "/system/builder/llm/decider.json", write to %decider%` | the common and popular actions (see Data flow) |
| 19-23 | stage 1 | render the state and `decider1.template`'s questions; `llm.decider`; `build.pick` |
| 25-29 | stage 2 | the same with `decider2.template`, asking only what stage 1 left open |
| 31-35 | stage 3 | render `decider3.template`'s questions; only when it asks something, `llm.decider` (with stage 2's state) and `build.pick` |
| 37 | `call EmitBuildEvent kind="goal-decided"` | the build's progress channel |

- **Stage 1** asks each uncached, non-formal step one choice (which module does the main work, over every module's name) and one yes/no per **common action** (`decider.json`'s `common`).
- **Stage 2** asks only what stage 1 left open, as each step's `Pick` decides: the main module's action, a runner-up module, a module scored under certain, an if's branches, and, on a step stage 1 was unsure of, which **popular action** it uses.
- **Stage 3** asks a follow-up only where stage 2 picked a type to coerce to: which kind it carries (a number's decimal, a list's element), and whether the step marks it strict. A build with none skips it.

C# the steps go through:
- `llm.decider` → `PLang/app/module/llm/decider.cs` (`State` text, `Question` dict, provider `IDecider`). Its model is in its own setting, with its key and endpoint: `%!llm.decider.setting.model%` (`PLang/app/module/llm/decider.setting.cs`).
- `build.pick` → `PLang/app/module/build/pick.cs` (`Goal`, `Answer` dict, `Popular` list); it writes each step's `Pick`.
- `render template` → `ui.render` → `PLang/app/module/ui/code/Fluid.cs`.
- `read` → `file.read` → `PLang/app/module/file/read.cs`.

## Data flow

| variable | set by | its plang value | read by |
|---|---|---|---|
| `%goal%` | the caller (Start.goal's `%goal%`) | the goal being built | every template (`goal.Step`, `goal.Name`), `build.pick` |
| `%modules%` | `:16` | the module list (`module.list`) | `decider.state.template`, `decider1.template` (`modules | map: "Name"`, `where: "Name"`, `m.Action`, `m.Description`, `m.Notes`) |
| `%decider%` | `:17` `file.read` | **a lazy `file` reference** (`{file, json}`), not its content. See below | `decider1.template:28` and `decider.state.template:83` (`decider.common`), `decider.state.template:72` (`decider.popular`), and the goal steps `:23`/`:29`/`:35` (`%decider.popular%`) |
| `%stage%` | `:19`, `:25`, `:31` | number 1, 2 or 3 | `decider.state.template:33,61,69` (stage 3 renders no state) |
| `%state%` | `:20`, `:26` | text (the rendered state) | `llm.decider State=` |
| `%questions%` | `:21`, `:27`, `:32` | text (rendered JSON) that the `Question` slot takes as a dict | `llm.decider Question=` |
| `%answer%` | `:22`, `:28`, `:34` | the decider's answers, a dict keyed by question id (`s<index>_@module`, `s<index>_<module.action>`, …) | `build.pick Answer=` |

`decider.json` (`os/system/builder/llm/decider.json`) has two keys:
- `common`: an **object** keyed by action name (`"variable.set"`, `"goal.call"`, `"output.write"`, …), each `{ "true": "<what yes means>", "false": "<what no means>" }`. The templates iterate it as pairs: `c[0]` is the name, `c[1].true` / `c[1].false` the criteria.
- `popular`: a **list** of action names, offered to an unsure step in stage 2.

**How `%decider%` reaches the templates:**
1. `file.read` answers a `file` reference: nothing is read at the step (`file/read.cs:43-57`).
2. A template reads a variable when it names it, through the variable's own door (`Fluid.cs`, `Memory.GetValueAsync`).
3. The file's value door reads the bytes and decodes them by their format (`type/item/content/this.cs:90-104`). json is item's `json` kind, which parses them once into plang values: an object a `dict`, an array a `list` (`type/item/kind/json/this.cs:76-99`).
4. Fluid receives any plang container (an item that is not a leaf) through one value, `Fluid.Item`, which reads through the item's own doors: members and indexes through its `Get`, children through its `EnumerateItems`. A container that says it holds its children by position (`item.IsSequence`: a list, a table) reaches Fluid as an array (`join`, `sort`, `map`, `where` act on it); any other is a hash whose `{% for %}` yields `[key, value]` pairs. So `decider.common` iterates its pairs and `decider.popular | join` joins its names, whatever container carries them.

**From the goal side,** `%decider.popular%` (`:23`, `:29`, `:35`) navigates in plang: the file reference narrows to its content on first touch (`type/item/file/this.cs:49-55`) and the dict answers `popular`, so `build.pick` gets its list.

## Contracts

- Stage 1's questions include **one yes/no per common action per asked step**. If `decider.common` renders nothing, stage 1 silently asks only the module choice, and every common action (on.error, variable.set, goal.call, …) is never asked.
- The question keys and wording are pinned as C# goldens by `PickListTests` (`PLang.Tests/Wire/App/Decider/PickListTests.cs`, `pick_golden.json`) — re-pinned from C# through its `AcceptTheFixture`/re-pin path after any intended change.
- `build.pick` needs `Answer` as a dict and `Popular` as a list.

## How it's tested, and what the tests don't see

- `RenderTests.Render_AReadJsonFile_IteratesItsDictAndList` (`PLang.Tests/Modules/App/Modules/ui/RenderTests.cs`) pins the real path: `file.read` of a json file, `variable.set` from `%!data%`, then `ui.render` iterating the object and joining the list.
- `PickListTests` (`PLang.Tests/Wire/App/Decider/PickListTests.cs:55-70`) renders the templates and compares them with the pinned C# golden (`pick_golden.json`). **It sets `%decider%` to a native dict it built from `JsonDocument` (`:59-60`, `Answer(…)`), not through `file.read`**, so on its own it can't see how the real `read … write to %decider%` value reaches Fluid; the pin above covers that.
- The golden pins the prompts the builder *should* render; it is a pure C# fixture (the former Python eval under `tools/decider/` is retired).
- The builder check (rebuild with the target `.pr` moved aside, then compare) is **not** masked by the LLM cache: `OpenAi.ComputeCacheKey` hashes every message's role and content plus model, temperature, schema and format, so any prompt change misses the cache. `llm.decider` has no cache. What it can't see is a bug present both before and after ("byte-identical" compares with the previous build), or a rendering change that yields the same `.pr`.

## Known issues

- **Fixed 2026-09-28 (app-systems, decisions 152/153/154): `decider.common` rendered nothing in the real builder.**
  - `%decider%` was a file reference whose content was `clr(JsonElement)`; Fluid's old converter knew only `dict`/`list`/`JsonNode`, and its door accessor handed the `clr` itself, so `{% for c in decider.common %}` iterated nothing and `decider.popular` rendered as its raw json text. Stage 1 never asked the common questions.
  - **It never worked.** A bisect with the pin failed at every commit back to `bec5f56df`, the commit that introduced `decider1.template` (decider v5). `PickListTests` always injected a parsed dict.
  - Fixed in `Fluid.cs` by one value over any container (Data flow, step 4), replacing the `dict`/`list`/`JsonNode` switch. Nothing changed in the goal.
- **Open:** with the common questions asked, `system/error/Show.goal` step 1 (`… on error 404 call Fallback then retry once …`) is refused: the LLM writes `RetryCount=1` for "retry once", and the invented-number check refuses a number the step's text doesn't hold. `BuildGoal/Start.goal` is refused too: for `if %goal.IsCached%, return %goal.Cache%` the LLM puts `goal.return` beside the if, and for `if %goal.Step.IsCached%, return` the decider doesn't list `goal.return`. Decider/teaching quality — the builder's.
