# sensitive 88, 89, 90 (e932677f1, d105caf2c): PASS. One of the two error texts in 89 is not in.

## Not done, though ruled in 89
**A file that can't be read still says `failed to read %%`.** 89 (2) says the error names the variable the step wrote.
The commit changes the `Keep` text only (its message says only that). Run, the same before and after, on
`Parameter`, `Environment`, `Keep`, `Header`, `output.write(Data=%cfg.a%)` and a variable set from `file.read` of a bad
json file. It comes from `type/item/source.cs:280`, on a Data with no name, so it is older than the branch and not an
option's matter. I don't fail on it: no secret, nothing wrong is done. It should be done or struck from 89.

## 89
- The number `Holds` asks `row.Peek()`. The coder's test holds my four shapes; green.
- `Keep`: what is no name is said as it shows (`'{"a":"****"}'`, `'["a"]'`, `'HOME ****'`), no C# type name. 60 runs of
  `%keeps.random%` with a secret in three of the four: 0 had it out.

## 88: a dict where a list is taken
Run before and after, `{…}` and `{}`. No caller found that relied on the empty one, `os/` included (its `llm.query`,
`permission.give` and `ui.render` give literal lists).

| step, given a dict | before | now |
|---|---|---|
| `terminal.start Parameter` | nothing sent, silent | its json, one argument |
| `terminal.start Keep` | nothing kept, silent | `KeepInvalid` (`{}` keeps nothing) |
| `permission.give Verbs` | **gave read**, ok | `CreateItemDeclined` |
| `signing.verify Contracts` | **verified**, ok | `ContractMismatch` |
| `signing.sign Contracts`, a secret inside | ok, signed without them | `SecretInContract` |
| `task.wait List` | ok, `[]` | `NotA` |
| `test.tag Tags`, `ui.render Parameter` | ok, nothing of it used | the same |

`Verbs` and `Contracts` are the two that matter: each answered ok and did something the step didn't ask for.
`window.call Parameter` (by reading): a dict now reaches the page as `{"": {…}}` where it was `{}`; neither is what the
step means, as with `ui.render`. `permission.give`'s refusal says `%% holds a dict`, the same nameless Data.

## The screen's answer
`parent.Json` is the same code the screen had, and `app.parent` is made with every app. By reading.

## Run
- Sweep: 1 red of 3038 in Modules (the teaching file), my 60-send probe in it; the other suites green.
- 60 sends for each of the 16 shapes, `Parameter` and `Environment` among them: 0 had the secret out.
- No bench: nothing here is on birth, a request or the store.
