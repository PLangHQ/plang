# equal-and-empty: codeanalyzer v1, the one review of the whole branch

At d52dc4bf2, against origin/runtime2 (c8e643a0e). **Verdict: PASS. Nothing blocks.**

## The architect's questions

| Question | Answer |
|---|---|
| Does anyone still hand `path.Equals` a raw string? | **No.** Probe: `[Obsolete]` overloads for the raw type on path, kind, choice, bool, datetime, duration, guid, tag, binary and number, full build of PlangConsole: no production caller (a canary showed the warning does fire). A call through a static `object` can't be seen that way; by grep none. `path.Equals(path)` and its hash are unchanged, so security isn't needed. |
| Locked core | Surface golden matches start.md's table and decisions 28 and 38: `IsEmpty` (data, item, overrides), `Contains` on path and guid, `Order` on path and image, `Rank` on path, `Write(formal.Writer)` on text; `AreEqual` out of 12 types, `null.IsNullValue` out. I saw no member without a decision. |
| Is the `\` before `%` one rule? | One rule in several places (finding 3). They agree on everything tried: 2,219 generated texts written to formal and read back with no difference, and twelve steps run. |
| `Order` / `Equals` / hash | Agree as written; `EveryTypeTests` guards it. |
| assert beside `if`, a variable never set | Same answer (`VariableNotFound`) for all twelve operators, both sides. |

## Mutations (announced, reverted)

Parser's closing `%`, `Rendered`'s odd count, formal reader's plain read, formal writer's doubling, json source, json serializer's `\%` arm, `content.Write`, `Cover`'s doubled check and position cut, `path.Order`, `image.Order`, `item.Order`'s `Equals`, `text` and `directory` `IsEmpty`, `assert.compare`'s build refusal, `Reduce`'s written null. **Each turned a test red.**

## Findings

None blocks.

1. **Pattern: one door.** `assert.compare` calls `Operator.Evaluate` itself (`module/assert/code/Default.cs:27-31`); `if` goes through `condition/code/Default.cs:52-58`, which turns a thrown ArgumentException, Overflow or InvalidCast into `EvaluationError`. It also asks the `[Code] IEvaluator` for `Operands` only, so a replaced evaluator changes `if` and not assert. The plan says the two can't answer differently; by reading, they can here. No input found that does it. Branch.
2. **Pattern: the value answers.** `is empty` of a snapshot and of `%!app.parent%` with no parent went from yes to no (the second run), since neither overrides `IsEmpty`. The table says "everything else: never", so it follows the plan, but `snapshot/this.cs:69` still says "A snapshot that holds nothing is empty". No built goal asks either. Branch.
3. **Pattern: one question, one answer.** The `\` before `%` rule is written in the parser (`IsPlain`), `text.Rendered`, `text.Write(formal)`, formal's reader, formal's writer and json's source. Accepted by decisions 20 and 30 (sharing it needs a core member). Branch.
4. **Stray helper.** `goal/step/this.Validate.cs` `Meant` builds `variable.set(…)` text and runs formal's whole reader to read one quoted literal, once per literal. Branch.
5. **Special case by name.** `goal/step/action/this.Build.cs:144` keeps a written null by the property names `Operator`, `Left`, `Right`. Branch.
6. **Opened box.** `type/item/content/this.cs` `Write` decides to fill in by `read.Peek().Peek() is not byte[]`. Branch.
7. **Duplicates.** `image.Read` repeats `image.Open`; `path.Contains` and `guid.Contains` are the same three lines (sharing them would add to the core). Branch.
8. **A path and `""`.** A path that names the goal's own folder equals `""` (`%dir% == ""` is yes for the root folder), since a step's empty path resolves there. Branch (path had no `Order` before).
9. **Older, in touched files (boy scout).** `type/item/list/this.cs:470` `SortAsync` (db1bf3396); `type/item/path/this.cs:15` a `<summary>` with no member (6c08c44ed); `type/item/image/this.cs` `RequireStrictKind`/`CheckStrictKind`/`ValidateKind`, verb+noun (6c08c44ed, the last two interface members). The first two are a rename and a deletion.

## Bench

This box (i7-8665U), parent and tip alternating, tiered PGO off. No earlier row of the parent from this box.

| | c8e643a0e | d52dc4bf2 |
|---|---|---|
| Sub app birth | 39 KB | 39 KB |
| Root birth | 2196 KB | 2129 to 2135 KB |
| Root request | 3625 to 3633 KB | 3574 to 3576 KB |
| Sub request | 208 KB | 211 KB |

- Times overlap; held memory is flat.
- **Sub request +3 KB is the bench's goal, not the runtime.** Its two asserts were rebuilt as `assert.compare`. On a goal with no assert both sides give 140 KB; on the assert goal, run directly, 210 and 211 KB.
- Root request and root birth are at or below the lowest rows of this box.

`record.md`: the four rows added, the two planghost `decider-model` rows put back, the two `kept-values` rows named planghost (by their speed, 10 ms root birth, where this box takes 15), and the one-machine rule written at the top.

## Not done

The C# sweep and `plang --test` weren't run again (the coder's gate on 704421adc). The two forks that read the touched files whole read `item/this.cs`, `data/this.cs`, `list`, `dict`, `type/this.cs`, `kind` and the parser by their diff and excerpts, not whole.
