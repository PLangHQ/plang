# option-read, coder

**Version:** v1, part 1. Blocked on a question; nothing is built.

**What this is.** An option that the step gave and that can't be read should stop the step when the action reads it. Today
about 30 options go on as if nothing was given. The new type `data.option<T>` throws the read's error.

**What was done.** The baseline (`v1/baseline-tests.md`), the count of who asks quietly, and a check of the type's shape
against the compiler. No production code or test is written.

**The blocker.** `option<T>` can't override `Value()`: `data<T>` hides it with one that isn't virtual (CS0506). So a failed
option would throw only at its first read. `v1/plan.md` has the choices, tried in a small program outside the repo.

**Recommended,** in `PLang/app/data/this.cs:374`:

    if (!Success) { Fail(Error!); return Empty; }

**What's left:** all of part 1, after the answer to `v1/verdict.json`. The order is in `v1/plan.md`.
