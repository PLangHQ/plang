# Security v4 — db-stage1 run 1 (e202c67f32ba6dd86ab946557fc71b225ae4a27d)

**Pass.** No critical, high or medium open.

- Since a9b0eaef1 (v3's pass) only tests changed: four files under PLang.Tests. v3's review of the code stands.
- The new tests hold my conditions: the seven connection settings asked of SQLite itself, each list's refusals, and every
  action code against every list. Left open (codeanalyzer's note too): which pragmas `query` allows is pinned by few rows,
  so a widened list could go unseen. Run 2: name the allowed pragmas and a refused set.
- Throwaway probe (deleted, not committed), under the `nothing` list: these run without SQLite asking: `vacuum temp`
  (also with `into`: no file made, under any list), `explain vacuum`, `reindex nocase` with no index on it,
  `drop table|index|view|trigger if exists` of a name that isn't there, `create index if not exists` of one that is.
  Each changed nothing I could see and wrote no file.
- Added to finding 2 (low, events): `drop table if exists <name>` under `select` is refused when a temp table has that
  name and succeeds when none has: a yes/no on a guessed name. Unguessable temp names cover it.
- Findings 1 (a connection can have two holders: run 2, high once actions run) and 3 (nothing stops a statement) are
  unchanged.
- Not run: semgrep (not installed here), the full suite (the coder's gate).
