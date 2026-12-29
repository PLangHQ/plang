# option-read part 2, what was done

| Commit | What |
|---|---|
| 104aaee72 | tests 3, 10, 11 and 28 first |
| e1e70d476 | stage 2: an option is read as its own type; an empty one is its setting in every read |
| 80bdb8cfb | `on.error` whose retry or ignore a variable holds builds (decision 52); both its `Given()` gone |
| 6d5e7b75c | `View.Option` stops on a refused setting; `View.Given` for a step that takes nothing of the settings (the bool is gone); the terminal reads arguments and environment before anyone is asked (decisions 50, 51) |
| 24b2bc715 | stage 3: every option is read before the action does anything |
| c72844e09 | what goes: checks after a read, null guards on options, `Refusal(given)` in the dispatch |
| e5221c881 | `OpenAi.cs`'s private helpers, names only (decision 40) |

Held, not committed: `channel.set` reads its options itself, and the generated `Given()` goes (decisions 39, 47). The surface golden loses 17 lines, all that member, and gains none. It waits for Ingi.

## Seen red first, or by a mutation

- A refused settings row behind `http.request(Header=%n%)`, `%n%` null: the request went out without its headers.
- An os goal's `WorkingDirectory=null` or `Environment=null` read back from its `.pr`, with a setting behind it: with the line back at `Property[...] == null` the program starts unasked.
- 4321 in `%b%`, `channel.set(Buffer=%b%)`: the old `channel.set` gave the channel 4096, so a buffer from a variable that holds something was lost too.
- `Refusal(given)` taken out of the dispatch: the C# sweep is the same, test 10's walk over every option of the catalog in it.

## Checks that stay, on options that are plain `data` (decision 46)

`archive.pack` Value, `error.throw` Data, `llm.query` Schema, `loop.foreach` Collection, `on.cancel` Value, `output.ask` Variable, `variable.set` Value. `permission.give` keeps asking whether Expires exits.

## Existing tests corrected

Each set an option's C# property to null, which a run never does; they leave it out now, no assertion changed: `DownloadActionTests` and `ArchiveActionTests` (their helpers), `CallerDataTests`, `ModuleAddTests` (one renamed: `Add_NamespaceLeftOut_...`).

## Seen, not changed

- `terminal.start` as administrator (`type/program/this.Run.cs:29`) lists Input, OnOutput, OnError and Environment as given when they are not null, and an option never is. By reading: every such start is refused as `AdministratorNotSupported`. Older than this branch.
- `ui.render` keeps its null check on Template, whose comment says it is for actions made in C#.
