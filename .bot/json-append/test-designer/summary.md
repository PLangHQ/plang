# json-append, test-designer, v1

**What this is:** `append` to a `.json` file adds to the list in it, and one file is written by one step at a time.

**Done:** the plan's seven plang tests in `test/plan/json-append/module/file/append/`, indexed by
`test/plan/json-append/start.goal`; what they write is ignored in `.gitignore`.

**Not done:** not built and not run (the builder builds them). So the parallel test (200 rows, `cpu: 32`) hasn't been
seen to go red without the lock: run it once built, before the lock is in.

**Example:**
```plang
- append %second% to 'one.json'
- read 'one.json', write to %orders%
- assert %orders.count% equals 2
```
