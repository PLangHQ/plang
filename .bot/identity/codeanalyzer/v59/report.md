# codeanalyzer v59 — a122ece45 (merged 958e399bf): 151, `sign` opens what it signs

Verdict: **NEEDS WORK** (one reproduced courier hole in the rule's other half, K3 notes). Sweep: Modules 3 red — the standing baseline and two identity tests that failed only at load 15 (`Create_DuplicateName_ReturnsError`, `Create_DuplicateArchivedName_ReturnsError`: `SettingsError` where `DuplicateName` is expected; both pass 2/2 with their class at load 10); the other projects green; `plang --test` 326 / 325 pass / 0 fail / 0 stale / 1 skipped (`SignedKeepsItsValue` now green). Bench not run (load 10–16).

## What it fixes, and holds
`sign.Start()` opens the Data it signs (`if (Data!.Success) await Data.Value()`) before the identity signs: a step's literal is signed as the value it stands for. The pin runs a literal through the formal reader, signs, reads, verifies. The sign **action** is right.

## Security — can a courier still sign raw? Yes (reproduced)
Probe (throwaway, reverted, tree clean): `set %order% = {"total": 5}` (a literal, held unparsed); `Plang.Encode(order, Out)` (the wire's sign-if-missing), then `read %order.total%`, then `Encode` again.
1. send unread → encode OK, **decode ACCEPTED** (the layer covers the form that crossed).
2. read `order.total` = 5 (the first read rebinds the Data to the parsed form).
3. send again → the Data **still holds the layer** (courier signed it in place, K1) → far end **`DataHashMismatch`**; `verify %order%` → `DataHashMismatch`.
So a variable that is sent before it is read, then read, then sent again goes out with a stale layer and is refused. Same for any variable whose content is held unread (a file read, a parsed-on-demand json) that crosses a channel or an http response. Paths where it can still happen: **every `plang.Encode` of a Data that is still unopened and has no layer** (channel writes, `http` responses/`Default.cs:484/746` peers, archive `compression`, `item/this.cs:822`), and the snapshot (not an issue there: its wire is built fresh, opened by `Wire.Of`).
Pattern: the rule says an action that *uses* a value opens it. Signing uses the value (it hashes its written form), so **`identity.Sign` is the one that uses it**, whoever calls: the courier is not "only passing it on" when it signs. `Settle` in `Sign` (`identity.cs`) only follows a reference; it leaves a literal as held. Opening in the action fixed the action; the courier path signs the same unopened Data **in place**, and a read after that makes the layer stale. Two level-correct roots (the coder's choice): (a) open inside `identity.Sign` (one place, all callers; the action's line goes); or (b) the courier signs a copy for the write and doesn't leave a layer on the program's variable (K1 sets `Signature` on the variable's own Data at an egress write — the side effect that makes the stale layer possible; 147's drop covers a *change*, not a form-rebind read). (a) is smaller and matches 151.
Pin to add: the probe above (courier sign, read, courier again, decoded accepted).

## The other `Settle` users: use or pass on?
- `compare/this.cs:37` — **passes on**: `Settle` then `rows.Where(field, op, value)`; the operator opens what it compares (`Evaluate(data…)`). Not a signing path.
- `order/key/this.cs:45` — **uses**, and opens it right after (`read.Value()`). Correct.
- `text/this.cs:59` — **uses**, but opens the **item**, not the Data: `settled.Peek()` → `value.Open(context)` (`:61-62`), then writes `text` or `data.Output(...)`. Under K3 the check lives in `Data.Value()` (145); this path reads a signed arrival's content via `Peek`+`item.Open` and never calls it: **a signed arrival written to text/a file bypasses the check**. Same shape as the `Use` Peek I raised in v56, other door.
- `path/http/this.cs:309` — **uses**: `(await value.Settle()).Peek()?.Plain` writes the value's bytes with no `Value()`; the fallback `Mime("text/plain").Encode(text, value, …)` hands the unopened `value` to the encoder. Same K3 bypass (bytes of an unchecked arrival go out).
- Not asked, same family: `add.cs:18` passes on (then `Enroll` opens: uses), `call.cs:131` / `foreach.cs:105` pass on (parameter/item), `channel/type/goal/this.cs:133` unread, `variable/code/this.cs:42` unread — each worth one line in the K3 review ("Settle then Peek" is the grep).
K3 note: the 145 check is in `Data.Value()`. Any site that gets a value by `Settle()` → `Peek()` (+ `item.Open`) skips it. Grep `Settle()` followed by `Peek(` finds: text `Write` (`:59-62`), http `Save` (`:309`), `View.cs:116/442`. K3 must either make `Peek` on an unopened signed Data answer null (the plan) **and** these two sites must open through the Data, or they will write "nothing" for a good arrival instead of its content.

## Flake note
`Create_DuplicateName_ReturnsError` / `…ArchivedName…` failed with `SettingsError` at load 15 only; the test doesn't assert its first `Create` (`h1.Start()` unchecked), so the first failure is hidden. Same family as the NRE (K0) and `Unarchive` (v58): identity create/archive through settings under load. Ask: assert the first create's success so the held exception shows; the coder's `IsSuccess` prints its stack.
