# schema v5: mutations on part 1's rules, and the walk's cost with no rule

**Verdict: NEEDS WORK** (two test gaps; v4's `uri` finding stands until decision 58 is in). Code at 4204810e4.

## A field with no rule costs what it did
v4 compared different data: v3 measured rows of string, integer, boolean, number, string; v4 rows of five texts.
Same data, Release, three runs each, babc6ea24 (before part 1) and 4204810e4:

| rows | bytes a field, before and after |
|---|---|
| mixed (v3's) | 540 |
| texts | 664 |
| integers, numbers | 408 |
| booleans | 560 |

Now and then one run of the mixed set reads up to 20 B a field higher, on either side. v3's 27,394 KB was such a
reading. Part 1 added nothing to a field with no rule.

## Mutations
Scratch worktree, one build, each switched by an environment variable; `Schema*` tests (583, 94 red before any).

| Mutation | newly red |
|---|---|
| `minimum`, `maximum`, both exclusive: `<` against `<=` | 4, 1, 1, 1 |
| `minLength`, `maxLength` off by one; `Length` for runes | 1, 3, 1, 1 |
| `minItems`, `maxItems`, `minProperties`, `maxProperties` off by one | 2, 2, 1, 1 |
| `pattern`: no `End`; `$` in a set rewritten; escapes not skipped | 1, 1, 1 |
| `same`: capital and small as one | 4 |
| `same`: a list's length not compared | **0** |
| `same`: a dict's count not compared | **0** |
| `required`: says "is required" also of a field sent and refused | **0** |

### Gaps
1. `const` or `enum` with a list or an object: nothing asks that a shorter list or a dict with fewer names is refused.
   Without the count, `{"const": [1, 2]}` takes `[1]` (`Zip` stops at the shorter).
2. A required field sent with a wrong value: nothing asks that it is told once.
