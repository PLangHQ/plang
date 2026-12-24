# security v1 — never-set: PASS, one Medium to fix in this round

Head 48a818130, parent runtime2 aec406663. Probes are formal steps built and run with plang, no key. Probes 2 and 3 ran on eaa736e3b's build, probe 1 on 48a818130 (the only PLang/ change between them is the wording of `VariableNotFound`'s suggestion).

No critical or high. I agree with the architect on `IndexNotSet`.

## Findings (by pattern)

### 1. Medium — one question, one answer: `IndexNotSet` prints a variable's contents

`type/item/variable/code/Index.cs:78-82`. Older than the branch (same on aec406663), in a method the branch changed. The trigger is data from outside lacking a field.

```
- variable.set(Name=%prices%, Value={"basic": 5})
- variable.set(Name=%user%, Value={"name": "a", "password": "FAKE-SECRET-123", "token": "FAKE-TOKEN-456"})
- output.write(Data=%prices[user.plan]%)
```
prints
```
IndexNotSet (400): cannot navigate [%user.plan%]: the index %user.plan% holds nothing — %user% holds dict = '{name: a, password: FAKE-SECRET-123, token: FAKE-TOKEN-456}'
```
**Fix:** drop the value, keep the variable's name and type.

### 2. Info — a tool argument or field with no value passes the check

By decision 8. A name given with nothing in it is "there", so the step goes on. In a callee given `p: %data.nope%`, `condition.compare(Left=%p%, Operator="==", Right=null)` answers true. A guard phrased "is not 'no'" therefore passes when a model leaves the argument out. `file.list`, `file.delete`, `list.query` and `file.save` with such a value all stopped (run); I tried only these.

### 3. Info — a held error can get another action's parameters (from reading, not run)

`goal/step/action/this.cs`, `Dispatch`: `err = refusal; … err.Params ??= given;`. When the refusal is an error a variable holds and it has no `Params`, this action's are stamped on it. Decision 19 says it isn't changed. `Params` masks only `[Sensitive]` properties.

## The architect's five points

1. **A callee or tool and the caller's variables.** A name the call gives never falls through (run): a null and a missing field read as empty or unset, in the callee and in a goal it calls. `set default`, a member write and `add` on such a name stay in the callee; the caller's value is unchanged. A name not given is still read from the caller, as before. Tool arguments go through the same frame (read; the C# tests are the tester's run).
2. **Errors.** `VariableNotFound` carries names and type names only. A wrong-typed option's refusal quotes the value that failed to convert, and is now the answer where a NullReferenceException was (read). Finding 1 is the one that carries data the program didn't choose to show.
3. **One catch.** Nothing I found depended on an exception passing through. The step list already turned a NullReferenceException into a failed result; what changes is that the step's `on error` now takes it. It stays a failure (read).
4. **Writes to `!` names.** The build refuses a `%!x%` that names nothing of plang's (run). `%!data.x%` and `%!error.x%` writes didn't reach the program (run, with the error ignored; I didn't print the refusal). No permission check reads a `!` name from memory (grep).
5. **The check's read.** It reads only `!` paths that are pure lookups; shortcuts and methods are left to the action. A path under `%!app%` that opens a file still goes through the path's gate (read, not run).

## Other messages that quote a value (outside the branch's files, for the backlog)

From reading, none run unless said:

- `module/condition/code/Default.cs:67` — both operands' values. A plain dict compared with `>` answered `cannot order 'item' and 'item'` instead (run), so this line is not reached by that.
- `module/window/open.cs:27`, `module/window/type/window/this.cs:75,82` — the url or window name.
- `type/item/path/http/this.Address.cs:21,28,34`, `path/http/this.cs:75`, `path/this.cs:98` — the url or path as given (a token in a query string).
- Conversion failures quoting the input: `bool/this.cs:83`, `date/this.cs:55`, `datetime/this.cs:60`, `time/this.cs:55`, `guid/this.cs:55`, `duration/this.cs:59,97`, `duration/serializer/Reader.cs:28`, `size/this.cs:66,88`, `size/serializer/Reader.cs:24,28`, `number/this.Parse.cs:63`, `input/serializer/Reader.cs:64`. These are useful as they are unless the wrong variable is put in the slot.

Within the branch's files I found no other message that prints a value (`data/this.cs:441` prints a value only when it holds nothing). The list comes from two greps over `PLang/app`, so a message built another way could be missed.

## Not run

The C# sweep, `plang --test`, mutations, a tool call by a model, semgrep (not installed).
