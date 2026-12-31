# webserver, codeanalyzer

**Version:** v5, stage 2 run 1, round 3. **Verdict: PASS** (builder had nothing to do). Details in `v5/report.md`.

**What this is.** A web server that starts, answers a GET by running a goal, and stops.

**What was done.** Checked the coder's fixes for v4's two findings, probed the refusal's text with a throwaway C# test
(deleted), benched birth and request (row added to `Tools/Bench/record.md`).

**Carried on**

- Coder, in run 2: the `<summary>` for `Property(...)` sits on `_member` (`type/list/this.cs:386-388`).
- Architect: root request +29 KB over the parent needs its line in the branch's decisions; unused `context` parameters
  on three `type.list` members (locked) for the backlog; the open points from v3 and v4.

**Example**

```
before:  [{<the name before =>: made-up-value}]: made-up-value alone is one value with no name
now:     [{<the name before =>: %x%}]: %x% alone is one value with no name
```
