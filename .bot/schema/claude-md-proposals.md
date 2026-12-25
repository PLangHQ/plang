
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
