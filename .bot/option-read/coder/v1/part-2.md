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

Then: b553e83d4, a start as administrator and the last null checks (54); 95ff7678e, `channel.set` reads its options itself and the generated `Given()` goes, the surface golden 17 lines fewer and none added (39, 47, and 53, Ingi's yes); and the commit after it, security's F1: a clean start of an os goal that writes `Environment=null` took the setting's environment, unasked (red first).

After the codeanalyzer's v2 (decisions 56 to 58), one commit of fixes and one of names in `http/code/Default.cs`:

- `permission.give`: an empty `Expires` is its setting, or none: for the run alone.
- `file.read`: an empty `Template` is none.
- `terminal.start`: an empty `Input` is its setting, but not for a start trusted by its origin. An `Input` that can't be read stops the step; it was dropped and the program got nothing.
- `http.request`, `http.upload`: every option is read before the body or content is opened, the upload's `As` too.
- `error.throw` with no data leaves `%!error.data%` empty.
- Six empty options stay refused with `ValueRequired`, one test: `Actor`, `permission.give` Verbs, `file.read` Signature, `signing.verify` Contracts, `signing.sign` Expires, `condition.if` Operator.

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

Nothing left. `terminal.start` as administrator counted Input, OnOutput, OnError and Environment as given whenever they weren't null, which an option never is, so every such start was refused; it counts what the step gave now (decision 54), and the null checks on `ui.render`'s Template and http's Body are gone.
