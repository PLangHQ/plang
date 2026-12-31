# encryption stage 4, with a password

**Verdict: FAIL**, on findings 1 and 2. Both are small to mend.

## Findings

### 1. The limit on passwords at once can be got around (blocking)
`module/key/code/Default.cs`, `Place(int count)`: another number makes a new semaphore, all its places free. No place is lost (a cancelled wait throws before it takes one, a failed work gives it back, those at work return to the one they took), but places are made. Two askers whose `parallel` differs, taking turns, each get a fresh set: **8 of 8 asks got a place with the settings at 1 and 2**. A sub app reads its maker's provider, and any run may set its own number, so the memory cap (`parallel` × `memory`) is not held.

**Fix, tried and reverted:** trace 6's own design, one count of those at work, each waiting until fewer work than *its* number.
```csharp
while (true)
{
    Task left;
    lock (_gate)
    {
        if (_working < count) { _working++; return; }
        left = _left.Task;                       // a TaskCompletionSource(RunContinuationsAsynchronously)
    }
    await left.WaitAsync(cancel);
}
// leaving: lock (_gate) { _working--; _left.TrySetResult(); _left = new(...); }
```
With it: one at work, two asks for 1 wait and an ask for 2 goes in; a cancelled wait throws and takes nothing; after both leave, exactly one of the waiting goes in. The password tests had the same six reds with it and without it (the ones still coming).

### 2. Eager placement: every request builds the password's defaults (blocking by the bench's rule)
`type/item/setting/this.cs`, `Fill(born, …)` under `else if (empty != null)`, and `crypto/setting/password/this.cs`. **Root request 3,186 → 3,216 KB**, arriving with 60391656b.

| root request, KB, three each | |
|---|---|
| before stage 4 (fbc307713) | 3,186 · 3,189 · 3,183 |
| 6f7975d08 | 3,186 · 3,179 · 3,187 |
| 60391656b | 3,218 · 3,216 · 3,216 |
| 60391656b without the `Fill(born)` line | 3,191 · 3,192 · 3,191 |
| 6f7975d08 + 3 empty classes, or + 1 setting class | 3,179 to 3,192 |

So 25 of the 31 KB is the nested defaults, in an app that uses no password. It isn't the class count this time. One build of the crypto setting went from 5,360 to 10,441 B, so I infer about five builds in a request. Either the password's defaults are made when a password asks for them, or the decisions say why a request pays.

### 3. One question, one answer, on the element: `Contracts` reads the view's answer (not blocking)
`crypto/type/encryption/key/this.cs`: `if (View == global::app.View.Store) return null;`. How a Data is written and whether its signature asserts something are two questions that agree today. `Contract` must stay the hash on a whole key (a friend's value is opened with it), so the member to override is `Contracts`: null on the base, `Public` and `Password` answer it, as `Public` did before 60391656b.

### 4. `encrypt` with no algorithm still asks for the crypto setting twice (not blocking)
`crypto/encrypt.cs` for the algorithm, `data/this.Transport.cs` for the rest. An ask is 520 B.

## The architect's questions
- **A nested setting, at birth:** nothing. Root birth 2,087 · 2,086 → 2,090 · 2,083, sub birth 35 both.
- **When read:** an ask of a built setting is 520 B, as before. A build: crypto +5,081 B; call +288, math +144, debug +144. `set %!crypto.setting.password.passes% = 4` reaches the built setting.
- **A place lost:** never. See 1.
- **`Contracts`:** another's answer. See 3.
- **`encrypt` for the app itself:** 57,548 → 56,435 B, −1.1 KB, same probe both sides.

## Bench, the rest
Sub request 171 · 171 → 172 · 174. Times are unusable (load 7 to 80).

## Holds
- 6f7975d08: each part reads its own fields, and `Encrypt` is the key's math under its own name.
- At 6133737af: encrypting 230 of 230, encryption 84.
