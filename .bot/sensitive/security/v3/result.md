# sensitive — security v3: rulings 91 and 93 run again (53787829a)

Verdict: **PASS**. 92 is not built (97), so it was not run.

Run with made-up secrets against a local logger.

## 91 (as 94 rules it): held

Each row puts a kept value in the setting, writes, then sends.

Stopped, named the field, and the setting stayed as it was:
`%form%` whole; a dict from the step before; a dict naming the secret, set through a variable; a literal with `%form%`
inside; a text built around `%form%`; one member (`.x-data% = %form%`); a whole setting from `%options%` and from a
literal; a goal parameter; a received message nobody had read (as a member, inside a dict, as the whole setting); the
terminal's environment (whole, entry, member, whole setting).

Taken and sent with its characters: `{Authorization: "Bearer %pw%"}`, `.Authorization% = %pw%`, `%form.password%`, a
built text that is itself the secret, `{TOKEN: %pw%}` in the environment.

## 93: held for a secret

`role: %pw%`, a role from a variable, `images: [%pw%]`, `images` from a variable: plang's error, no characters.

## Notes (none open as a finding, no characters shown)

1. **A dict with a secret where 93 wants text** (`role: %form%`, `images: [%form%]`): the error is C#'s
   `MissingMethodException: Cannot dynamically create an instance of type 'System.String'`, not plang's words.
   Nothing is sent.
2. **A value that fails its read, written to a whole action setting** (a replayed message): the read's error is
   answered, then a `NullReferenceException`. `View.Judged` (`type/item/variable/code/this.cs:81`) doesn't ask
   `judged.Error` after the look, and `type/item/setting/action/this.cs:56` answers a null error. The setting stays as
   it was. The second line is not this branch's.
3. **A plang file read and set whole onto a setting** (`read cap.plang into %m%`, `= %m%`): taken, and the next
   request carried the secret as header `p`. The judge saw the file's bytes, the setting stored what they decode to.
   After any member read (`%m.n%`) the same write stops. This is 97's gap (a file is its bytes until read); said here
   because a setting is one more place it reaches, and the stored value is the decoded one.

## Not run

`add` to a list in a setting (94: not covered). `images: %pw%` written as a literal that is not a list does not build.
