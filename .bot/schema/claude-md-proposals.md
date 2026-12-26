
## architect — 2026-12-25
**Target:** /CLAUDE.md, "Speed record"
**Why:** Each branch is compared with its parent only, and passes when it is inside the band. A root app's first request grew by 450 KB (3,597 → 4,080 KB) from October to December that way, and no review stopped it. Ingi, 2026-12-25: "margt smátt gerir eitt stórt".
**Proposed change:** after "compares with the last row recorded on the branch's parent", add:

```
and with the lowest row on record for that number, since growth inside the band adds up over branches. What has grown is told by its parts, and each part goes or has its reason in the branch's decisions; "inside the band" is no reason.
```

## architect — 2026-12-25 (corrects the entry above)
**Target:** /CLAUDE.md, "Speed record"
**Why:** The reason given above is wrong: the 450 KB on the first request was outside the band, the codeanalyzer reported it on `identity`, and it was accepted there (identity 190). What does grow in small steps inside the band is a root app's birth: 2,163–2,184 KB (2026-12-20), 2,201, 2,217 (`sensitive`), 2,243 (`schema`), band ±25.
**Proposed change:** as above, unchanged.

## architect — 2026-12-26
**Target:** /CLAUDE.md, "Running plang Tests"
**Why:** From 1 October to 26 December, plang tests went from 345 to 353 while C# test methods went from 3,986 to 6,469, since no rule says when a plang test is owed. Ingi, 2026-12-26: "are we forgetting that, just surprised by the ratio", then "Yes" to the rule.
**Proposed change:** a bullet after "A plan's validation tests live in their own folder":

```
- **Everything a plan shows under "What the developer sees" gets a plang test**, one behaviour in each, written in words as a developer writes it (formal only for what no words can say) and built by the builder. C# tests keep the edges and the refusals. A new action, or a new way to say one, comes with its plang test on the same branch.
```
