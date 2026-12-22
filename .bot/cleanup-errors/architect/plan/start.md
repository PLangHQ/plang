# cleanup-errors

Cut from `backlog` 6a767c575, which is runtime2 e2d4485ee plus the merged list. Ingi, 2026-12-22: all the cleanup before the next big branch ("what about doing all the cleanup first?", "yes let's do that"). This is the first of two or three small branches: places where plang gives a wrong answer and says nothing. Decisions: `../summary.md`.

## Why

Each of these ends with a step that succeeded and an answer that is wrong. That is worse than a failure, because nobody looks.

```plang
- call LoadData id=%id%, cache for 10 minutes, write to %data%
```

**Before:** the second id gets the first id's data. **After:** each id has its own answer.

## 1. `encrypt` says it worked and encrypts nothing

`module/crypto/encrypt.cs:20` and `decrypt.cs:16` answer their input. So `encrypt %password%, write to %safe%` leaves the password readable, and the step succeeds.

- **Until plang can encrypt, both refuse**: an error with a key of its own, saying plang can't encrypt (decrypt) yet.
- The actions stay, so the word `encrypt` still has its own action and the builder doesn't reach for the nearest one (`hash`).
- `CryptoV1PassThroughTests` pins the wrong behaviour. Its tests are replaced by the refusals.
- Nothing in C#, `os/` or `test/` calls either one (by grep).

## 2. A cached step's default key is only its place

`module/on/cache.cs:48` keys by the goal's `Path` and the step's `Index`. Three wrong answers come from it, all by reading; each gets a red test before the fix:

| Step | What happens |
|---|---|
| `read file %name%, cache for 1 hour` run with two names | the second name gets the first file |
| two goals in one file, each with a cached step at the same index | the second goal gets the first one's answer: a sub-goal's `Path` is its parent's (`goal/this.cs:128-131`) |
| two cached actions in one step | the second action gets the first one's answer |

- **The default key is the action's own place and its parameters as they resolve for this run.** `goal.Address` already names a sub-goal apart from its parent (`goal/this.cs:222`).
- The parameters go into the key as a digest, never as text: a request's header can hold a secret, and a value can be large.
- Resolved the way the action itself would see them, after the before events. A parameter naming a variable that isn't there goes in as "holds nothing", and the action then runs and answers by its own rule: it may accept a missing option. A failure is never stored.
- **Every source that can decide an option is in the key**: the step's rows, the defaults frozen in the `.pr`, and what the settings answer for each option. So a changed setting is a new answer. The order between them stays the generator's alone.
- **A file, url or directory counts by its content**, opened as the channel opens it before a write (`item.Open`). A path is not content and counts as a path, so `read file 'x'` cached still answers without reading.
- **The actor's name is in the key**: an http request signs as its actor.
- **A parameter that can't be written** (a live browser page, a stream) gives no key. The step fails and says to name one (`cache for 10 minutes, key "x"`). It never runs uncached without a word, and it never answers from its place alone.
- **A named key that holds nothing, or an empty text, is the step's error.** Today it falls to the default key without a word.
- Otherwise a key the step names is untouched, and so is `ANamedKey_SpelledAsAStepsOwn_DoesNotFindItsAnswer`.
- **The limit, for the docs:** the key holds what the step names. A goal that reads a variable the call doesn't pass, or a template that uses one, isn't told apart by it.

## 3. `on error` with a filter that can't be read takes every error

`module/on/error.cs:147-160`: a `Status`, `Key` or `Message` that reads to nothing leaves no filter, so the handler takes every error.

```plang
- get %url%, on error %status%, call NotFound
```

Ingi ruled it (2026-12-22): such a filter doesn't match, and the error goes up the stack as if there were no handler. A filter the step gave (`IsInitialized`) that reads to no value answers false. One left out still means "every error". Pins for `Status`, `Key` and `Message`.

## 4. One saved setting of a type plang no longer has stops every start

`type/reader/Record.cs:37` asks the type list's throwing indexer for a name that comes from stored data, so a `KeyNotFoundException` leaves the read and the process ends (exit 134).

- A name the app doesn't hold **declines**, as the lines under it already do for a record a type can't take (`:46-48`).
- The settings read already keeps an unreadable row with its reason, and only a read of that setting answers it (`actor/setting/this.cs`). So the app starts, and that one setting says what's wrong.
- The same question at `Record.cs:22` and `:49`, and at any other reader that takes a type name from data. List them in the report.

## 5. `llm.query`'s `OnStream` never calls its goal and answers nothing

`module/llm/code/OpenAi.cs:204-217` leaves its loop on a TODO. Until it streams, a query with `OnStream` **refuses before it asks OpenAI**, so nothing is paid for. Streaming itself belongs to the LLM provider branch. The TODO branch and its body line go.

## 6. Two small ones, in the same spirit

- `type/item/kind/reflection/this.cs:254` and `actor/serializer/Snapshot.cs:20` read "a, b" as a third option. Do it as `choice/set/member` does since 9027555c7.
- `plang --debug=Start` is refused with "item cannot make a app.module.debug from a text". A path that holds settings, given a plain value, names its settings' path (`--debug.setting.goal=Start`). One generic line, no code per mode (identity 107, 108).

## 7. A question over a value that couldn't be read

From the codeanalyzer's table (`../../codeanalyzer/options.md`, rows 4-11, 13, 14-17).

```plang
- if %file% does not contain "error", call Continue
```

**Before:** a file that can't be read answers true, and `Continue` runs. The same for `in`, `starts with`, `ends with`, and for `assert … not equals`, `is false`, `is null`, `does not contain`, which pass. **After:** a read that failed is the answer, with its own error. A variable that isn't set stays null, as today.

## Not here

- **Options that can't be read, everywhere else**: 73 in the codeanalyzer's table. A variable that was never set stops the step (Ingi, 2026-12-22, decision 11). Its own branch, next after this one, with one place for the rule.
- **A packed value expires after 5 minutes**: needs a design.
- **`save %orders% to file.csv` writes no CSV**: the coder reports what is in the file today. Nothing is built.
- **Already fixed on identity, taken off the list:** a failed read that stuck to its variable (`AFailedUseTests`) and a module option that read back null (`AModulesActionOptionReadsBackTests`).

## Tests

Each behaviour red before its fix, at the path of what it tests: C# in the matching project, and goals in the concept tree (`test/module/on/cache/…`, `test/module/on/error/…`), not under `test/plan/`. The two default-key goals that matter most to a developer (two ids, two goals in one file) are `.goal` tests, built by the builder.

## Teaching and docs, once the C# stands (the builder, one pass)

`crypto/encrypt.description.md` and `decrypt.description.md` ("v1 returns input unchanged"), `on/cache.examples.md` ("left out, the step itself is the key"), `llm.query`'s stream text and `docs/modules/llm.md:133`. One re-pin for all of them.

## The line

coder → codeanalyzer → security (1, 2, 4) → builder (teaching, two goals) → tester → docs. Merging into runtime2 is Ingi's.
