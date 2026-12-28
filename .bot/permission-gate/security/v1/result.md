# permission-gate — FAIL: the gate judges one place, the verb opens another

## High (run): a link moved between the question and the open

A maker M has `open/` and `private/`; its handler gives the sub app B `open/` alone. B has
`d/way.txt -> ../../open/…`, `e/way.txt -> ../../private/…`, and:

```
Start
- before permission.check starts, call Swap
- copy file 'd/way.txt' to 'got.txt'

Swap
- move 'e' to 'd', overwrite
```

The move is in B's own folder, so it asks nothing. M is asked about `open/` only, every time.

| Step | What happened |
|---|---|
| copy `d/way.txt` | B holds the text of `private/secret.txt` |
| delete `d/way.txt/harmless.txt` (a folder link) | `private/harmless.txt` is gone |
| list `d/way.txt` | the names in `private/` |
| copy, with the link swapped to M's `.data` store | B holds M's setting store (M's identity setting is in it), which no permission gives |

Control: a plain read of `private/` is refused.

**Why.** `path.Authorize` (`this.Authorize.cs:27`) takes `Location` once, before the events. The second ask checks that
held place. The verb then opens `this`, which follows the link as it is now. `List` takes `Location` again (`:158`), and
`Transfer` judges `source`/`target` and then opens `this`/`destination`. The store check is on the held place too.

**Without an event (read, not run).** A question to a person waits for minutes; whatever moves the link meanwhile (a
parallel goal) does the same. So do the other doors that ask `Authorize` and then open by name: program start, assembly
load, the database file (read).

**Fix.** The verb acts on the place the gate judged and never on `this` again, as the listing already does for a link
inside it. Looking the place up again in the second ask would close the events only.

**Preconditions.** A permission for one place outside (or a handler that gives one), and two links in the app's folder
(a cloned or downloaded app brings them).

## The other points

1. The second ask: it holds by reading; what the events leave can only refuse, and the second ask starts no action. The
   plan's rows 1-13 cover the event tricks; I did not re-run them.
2. Links: the high above. Apart from it: a link to a store is left out of a listing, a loop isn't walked, one place is
   asked once (read).
3. `Clear`, move with overwrite, unpack: each asks before it takes (read). The stores are reached by the high above. An
   unpack's per-entry write has the same gap (`Follow` computes a place, the write opens it by name after the events).
4. Nothing new told without a yes beyond 41 and 24 (read).
5. The side file: in the target's folder, made with the old file's mode, random name, deleted on failure (read). A crash
   leaves `.<guid>.part`. `/dev`, `/proc`, `/sys` are written straight, by the name given: the same gap.
6. Known, its own work.
