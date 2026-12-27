# Loop Module
Iterate over a collection, executing the remaining step actions once per item

## The work per item is its own action

`foreach` repeats the rest of the step for each element of a collection. What you do with each element is a separate action after it — usually a `call` to a goal:

```plang
- foreach %products% as %product%, call ShowProduct product=%product%
```

`foreach %products% as %product%` binds each element to `%product%`; `call ShowProduct product=%product%` is the per-item work, passing the element on. Without `as`, each element is `%item%`.

## Dicts: binding the key too

Over a dict, each value binds to the item; add `with key` to bind its key:

```plang
- foreach %person% as %value% with key %field%, call ShowEntry field=%field% value=%value%
```

## Counting and running totals

A goal called from the loop updates the caller's variables, so a running total works:

```plang
- set %count% = 0
- foreach %items%, call CountItem
- write out "Total: %count%"
```

With `CountItem` doing `set %count% = %count% + 1`, a three-item list prints `Total: 3`.

## Strings are atomic

A string is one value, not a sequence of characters: `foreach %greeting%` where `%greeting%` is `"hello"` runs once, with the whole string — not once per letter.

## foreach
Iterate over Collection, binding each element to Item (and its key or index to Key) and executing the remaining step actions

- foreach %items%, call ProcessItem item=%item%
- foreach %parts%, call Handle piece=%part%
- foreach %rows%, write out %item%
- foreach %products% as %product%, call Handle
- foreach %prices% as %price% with key %sku%, write out "%sku%: %price%"
- foreach %goals% in parallel(cpu: 2), call X, write to %task%
- foreach %orders% in parallel, call Ship, write to %task%

| Property | How you say it | Type | Required | Default | What it changes |
|----------|----------------|------|----------|---------|-----------------|
| Collection | `foreach %list%`, `for each %order% in %orders%` | item | yes | — | the list or dict to walk |
| Item | `as %part%`, or a goal called for each one with an argument that stands for one element (`call X p=%part%`, meaning: call X with each part) (else it is %item%) | variable | no | item | the variable each element is bound to · never the variable the step gives as the key |
| Key | `with key %sku%`, or an argument of the called goal that stands for the element's key | variable | no | — | the variable the key or index is bound to |
| Parallel | `in parallel`, `in parallel(cpu: 2)` | parallel | no | — | run the items side by side |

**Returns:** the loop's own answer: run one after another, a summary `{count, complete}` (how many ran, whether it finished); run in parallel, the loop's task (awaited later with `wait for`). A `write to %x%` at the end of the step keeps that answer — the loop's, not the per-item work's — so it is most often a parallel loop's task. A sequential loop usually has nothing to write.
