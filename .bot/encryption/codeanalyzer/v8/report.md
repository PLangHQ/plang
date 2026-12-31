# encryption stage 4, mended

**Verdict: PASS.**

- **The limit holds.** Eight asks with `parallel` 1 and 2 taking turns leave 2 at work (before: 8 got a place). `Contracts` is `Public`'s and `Password`'s own answer, null on the base. encrypting 232 of 232, encryption 84.
- **The cancelled wait's test is red both ways it can be wrong:** a cancelled wait that takes a place (red after its 30 s limit), and a wait that ignores the cancel (red at once). Green with the code as it is. Both mutations reverted.
- **Root request: 3,181 · 3,178 KB** (before stage 4: 3,186 · 3,188; as reviewed in v7: 3,213 · 3,219). Root birth 2,089 · 2,088, sub birth 35, sub request 172 · 174. Two rows in `record.md`.
- **My cause in v7 was wrong.** The line was the right one (without it, the request was back), but no request builds the crypto setting: it was `NullabilityInfoContext` over `call.setting`'s `frame` and `diff`, now asked only of a member that is null. I had inferred five builds and should have counted.

## Two notes, neither blocking
- **A stricter asker can wait for ever.** At 1 it goes in only when none is at work, and askers at 2 that keep coming never leave it so: there is no line, so no turn. It is the shape I proposed. Only where two numbers are set and the higher one is never idle; a cancel still ends the wait.
- `type/list/Code.cs`: `member.IsDefined(…, inherit: false)` before `GetCustomAttribute` no longer finds a `[Default]` declared on a base's property that a setting class overrides. No setting class does that today.
