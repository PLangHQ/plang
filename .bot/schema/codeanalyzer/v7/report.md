# schema v7, ahead of the review: does reading part 2's schemas end?

**Verdict: NEEDS WORK.** No. Code at c594022d6. The rest of part 2 is not reviewed yet.

## Two names that combine each other never finish reading
```
$defs  P: {type: object, properties: {f: {allOf: [{$ref: #/$defs/P}, {$ref: #/$defs/Q}]}}}
       Q: {type: object, properties: {f: {allOf: [{$ref: #/$defs/Q}, {$ref: #/$defs/P}]}}}
root   {properties: {p: {$ref: #/$defs/P}}}
```
`set %x% = {p: {f: {}}} as e.schema.json` was still reading after 65 s, 62 GB allocated, nothing held; the step can't be
stopped. P with itself twice, and one way (`Q.f` is P), read in under a second.

Why: what `P.f` and `Q.f` are together is a new schema, its `f` another, and so on. `Both` asks `Has(one, other)`, which
knows "already has it" only by the same object (`schema.Is(schema)`), so `{P,Q}`, `{Q,P}` and every nesting of them are
different. 40 schemas after 0.3 s, 50 after 9 s: each also costs about twice the one before.

## The walk over parts visits one as often as it is named
`schema.Is` (all three) walks `Part` with no memory of where it has been. `d1: allOf[d0, d0]`, `d2: allOf[d1, d1]`, …:
a value of the last asked `is other` takes 56 ms at 14 deep, 96 ms at 18, 1,295 ms at 22; 30 would be minutes. A chain of
ordinary `$defs`, no cycle.

## One root
A schema put together is known by the objects it was made of, not by which schemas are in it. Whose decision: the
schema's. It can hold what it is made of once each, all the way down (a set, made where it is made). `Is` then looks
once, and `Both` asks for the schema of that set, made if there is none: there are only so many sets of the schemas in
the files, so it ends, whatever names what.

## The fixes, checked against the same probes (b647704ef, 9e9f4a756)
Release, load 34. The files of this check only; parts 2 and 3 are still to be reviewed.

| File | |
|---|---|
| P and Q combining each other | read in 58 ms |
| q0..q9 (512 sets) | read in 99 ms |
| q0..q10, q0..q20 | refused by name in about 100 ms |
| a ring of 10, 50, 200, each combining all | 13 ms, 199 ms, 3.2 s (926 KB of file) |
| two records with 300 and 990 shared fields, each its own type | 199 ms, 593 ms |
| `allOf` chain of one twice, 22, 500, 2000 deep | 11 ms, 204 ms, 2.7 s (402 MB) |
| `dict` of `path` or `variable`, word or type | refused, "a dict can't be of …" |

87's 1,000: quick enough (a refusal takes about 100 ms), and enough: a ring makes one set however long, and reaching it
takes over 1,000 fields that two records each say differently.
