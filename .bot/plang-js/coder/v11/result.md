# coder v11: result

Commit: `86bb49ba7f`. No C# production code and no `.pr` changed. The test designer's 47 red are green.

## What was built
| | Where |
|---|---|
| `element`, its verbs | `type/item/element`; what a verb does: the one map in `screen/element/this.ts` |
| `call`, a goal only | `type/item/call/this.ts` (its three folders under it are gone) |
| `event` | `type/item/event`; bound on the elements that are there, held by the user actor, gone with its element |
| `navigate` | `type/item/navigate`; `Page.move` changes the address |
| `on.click`, on any element | `screen/element/on`, `Element.click` |
| `app.type.error.on.show` | `error/type.ts`; handed the error |
| only `false` stops | `event/on`: `On<T>`, `DataOn`, `ErrorOn` |
| the depth limit, 16 | `channel/answer`: what comes back to one who asked. `Message` is an answer with a request |

## Decided here, each with a test seen red with its rule taken away
- **`hide` hides what the page's own style shows** (a `display:flex` spinner). It sets `hidden` and `plang-hidden`, and one style rule of plang.js hides what has both. `show` brings an own `display:flex` back.
- **A click's `false` reaches the browser at once,** so it also stops a checkbox or a submit button. A `before` that has to be waited for is too late for what the browser does itself; plang's own links wait for it.
- **A click runs the moments of what is around the element too,** as in the browser.
- **An error's `before` that throws:** the error is shown, and that failure too, with no moment of its own.
- **What an answer shows after it navigated is at the new address.**
- **Once a call is too deep, that answer makes no more calls.** With two calls in each answer, a limit on depth alone would allow some 65,000 requests.

Also with tests: a `submit` event from the server, and an event on a moment there is none of.

## Names that differ
- `Answer` and `answer` where 2a had `Message` and `message` for what lands and fails.
- An entry that says nothing is `ValueRequired`, C#'s key (it was `CallInvalid`). New keys: `CallTooDeep`, `MomentNotFound`, `EventInvalid`.

## What in the plan didn't hold, or changed
- `plan.md` hands the error's `before` the element as well; the brief says the error, and that is what it gets.
- `await app.goal[x].call()`: when the last of the answer is a `call`, it now answers what that goal answered, not the `call`. An event needs it, to know that an action failed.

## For the architect
1. **The signed call inside an event (30).** A list entry marked `@schema: signature` is no row, in C# (`serializer/json.cs`, `IsDataMarked`) or here: it would be read as a dict and shown as text. By reading, not run. 3b needs a shape for it.
2. **The same event sent twice is bound twice,** so a click runs it twice. A goal that binds on an element outside its own `plang-target` does that at each call. By reading, not run.
3. A form with a file to send stays the browser's, so its `submit` moment doesn't come (as in 2a).

## Smells checked
Second answer, fork, verb+noun, naked collection, late stamp, creative name, static without consent, runtime code for tests: none found. `Element.verb` is a static that reads the class's constant map.

## Gate
`./dev.sh full` on `86bb49ba7f` (planghost), once:

| Suite | Total | Failed | Skipped |
|---|---|---|---|
| Modules | 7952 | 1 | 6 |
| Types | 1437 | 0 | 4 |
| Wire | 932 | 0 | 7 |
| Data | 975 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1689 | 0 | 6 |
| plang tests | 601 | 0 | 1 |

The one red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: known, the container runs as root.
