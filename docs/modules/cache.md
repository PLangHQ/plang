# Caching a step

`cache for` after an action keeps its result. While the entry lives, the result answers in the action's place and the work is skipped.

```plang
- http get 'https://example.com/rates', cache for 10 minutes, write to %rates%
- read %path%, cache 1 hour sliding, write to %content%
- call LoadUser id=%id%, cache 10 minutes by "user-%id%", write to %user%
```

`sliding` makes each hit keep the entry for another full duration. Only a success is kept: a failure, and what `on error` recovers with, are never cached. The entries live in the app's memory.

## The key you get without naming one

With no key, an entry belongs to:

- who runs the step,
- where the step stands (its goal, its step, its place in the step),
- what it runs with: its options, the values of the variables in them, and the settings it uses.

So one step run for two values keeps two entries:

```plang
- call GetPrice product=%product%, cache for 10 minutes, write to %price%
```

A variable counts by what it holds: a list that got a new item, a file whose content changed or a value signed by someone else is a new entry.

## A key of your own

```plang
- call GetPrice product=%product%, cache for 10 minutes, key "price-%product%", write to %price%
```

A named key is the whole key. Every step that names it shares the entry, whoever runs it, so put into it everything that makes the answer different. A key that is empty fails the step with `CacheKeyEmpty`. A key that names a variable never set stops the step with `VariableNotFound` before it runs.

A step that runs with a value that has no written form can't be told apart from another, and fails with `CacheKeyNeeded`. Name a key.

## Limits

- **A called goal's own variables aren't seen.** If the goal reads a variable it isn't passed, the key doesn't change with it. Pass the variable, or name a key. The same holds for a variable used inside a template file that an action opens by its path.
- **A url counts by what it holds.** A step that runs with what you `read` from a url makes plang download it once for that `read`, also when the answer is found in the cache. A page that changed is a new entry. If the download itself is what you want to save, cache the `read`, or name a key.
- **A step that uses `%NowUtc%` never finds its answer again.** The time is new at every run.
- **Every different value is kept until it expires.** A step cached on what users type fills the memory with their entries: give it a short time or a named key.
- **A very big value costs time on every run**, hit or miss, because the key reads it whole. Name a key.
- **Who signed a value, and the contracts it was signed for, are in the key; when it was signed and when it expires are not.**
- **Don't cache a step that checks a signature.** Once kept, "valid" is still the answer after the signature has expired. Check it in a step of its own, before the cached one.
