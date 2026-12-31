# Caching

For someone writing a program. The question this page answers: how do I keep the answer of a step so the next call does not redo the work?

Put `cache for <duration>` on the step:

```plang
Start
- save "first" to file 'cached.txt'
- call ReadCached
- save "second" to file 'cached.txt'
- call ReadCached

ReadCached
- read file 'cached.txt', write to %value%
    cache for 5 minutes
- write out "read: %value%"
```

Output:

```
read: first
read: first
```

The file changed between the calls, and the second read still answered `first`. The cached answer stands in for the read, and the read did not run. (`test/module/on/cache` passes.)

## A key and sliding

- `cache for 5 minutes, key 'myKeyTest'` names the entry. Left out, the step itself is the key. The repo's `test/module/on/cache/basic` uses it.
- `cache 1 hour sliding` keeps the entry another hour on each hit. From `os/system/modules/on/cache.examples.md`; not run here.

The duration can be a variable (`cache for %howLong%`). When it was never set, or does not hold a duration, the step stops before it runs, and the step's `on error` can catch that.

## Caching a database step

With no key named, a cached database step keeps an answer for each database: after `set data source users/%user.id%`, each user has their own, also for `call LoadOrders, cache for 5 minutes`.

Two things the key doesn't know:

- **A key you name is yours alone.** `cache for 5 minutes, key 'orders'` on a user's database is one answer for all users. Put the user in it: `key 'orders-%user.id%'`.
- **What the called goal picks or reads by itself.** A `call Read, cache for 5 minutes` whose goal `Read` says `set data source users/%user.id%` itself gives every user the first user's answer. The same holds for a goal that reads a file by `%user.id%` or uses it in its SQL. Set the data source before the call, or cache the step inside the goal.

See [databases](databases.md).

## One cache for every run of an action

A cache can be bound on an action, so every step that runs it is cached without writing `cache for` on each:

```plang
Start
- save "first" to file 'cached.txt'
- before each file.read, cache for 10 minutes
- call ReadIt, write to %first%
- save "changed" to file 'cached.txt'
- call ReadIt, write to %second%

ReadIt
- read 'cached.txt', write to %content%
- return %content%
```

`%second%` is `first`: the same step read again, and the cache answered. Each step keeps an entry of its own, as with `cache for` written on it, so two steps that read the same file don't share one. `before each timer.sleep, timeout after 100 ms` binds a timeout the same way, a deadline for each sleep alone. A cache or a timeout goes on an action, not on a goal or a step. (The test is `test/plan/cleanup/module/on/cache/EveryReadIsCached.test.goal`.)

## What a cache hit means

A cached answer is `%!data%` as if the step had run. A recovery is never cached (`test/module/on/cache/RecoveryIsNeverCached.test.goal`, passes).

Not tried: when an entry expires, and a cache across runs.

The action: `os/system/modules/on/cache.description.md`.
