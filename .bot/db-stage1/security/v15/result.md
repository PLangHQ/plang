# security v15: run 9 (d9a8ef156)

**Verdict: pass. No critical, high or medium. 15 is fixed. Two low ones, neither worth a round of its own.**

## The brief's points

**2, two users and one file.** Closed. A name with a variable takes no path (`source/list/this.cs`, `Said`), in the build and
the run. I tried the other way in: a fixed data source whose `path` is another's file under `.data/.db` (the program's own,
`users/5`, the app's store). The run's gate refuses all three (`PermissionDenied`, "in an app's stores").

**3, what a build opens.** Nothing found outside the app's folder. The databases are in memory, each held to 64 MB; a
statement of a setup step has the five seconds. A setup goal named with `..` is refused, and an absolute path is read from
the app's root. In memory, N setup goals are N times 64 MB at most; not measured, and only a made-up app gets there.

**9, a database nobody checked.** The run is as it was: the same allow list on the connection, whatever the build took.
The build still refuses a write under `select`, a second statement and `attach`. By reading: where SQLite stops at a name
alone (ambiguous, a count of columns, a conflict target) the step is built with no statement judged; the run judges it.

**12, the name in the message.** Names only, from Setup's words, never a value or a file's content; over 64 characters or
with a control character it is left out. U+2028 passes that test. It is the developer's own text. Informational.

**17 and 18, ids.** An upsert that changes the row with plang's new id stops with `ValueExists` in its transaction. The
allow list refuses a trigger's update, so a trigger can't set the mark. The ids keep growing across the change of layout.

## Findings (by pattern)

**17, low. One question, one answer: "was the id taken" is asked of a changed row only.** A new row whose id another's has,
by chance, is dropped without a word, where a plain insert stops: `insert or ignore` (older), and
`on conflict do update ... where` that is false (SQLite alone, both run: no row back, nothing written). A table
`without rowid` is changed, as the coder says. Odds: about one in two million per millisecond two programs share. No change
asked; if it is taken up, the answer "no row" for a row plang numbered is the one place to look.

**18, low. A build takes a data source the run refuses.** `create data source other, path .data/.db/data/data.sqlite` builds
with no word and then stops the start with `PermissionDenied`. The build doesn't ask what `folder` asks (the place in a
store; by reading, also a path that is no file, or a value too long for a folder). Nothing is opened either way. It is the
brief's "a mistake in `create data source` stops the build"; for the backlog.

Carried: 6 (`replace` also deletes the row a new id collides with), 2, 7, 8, 9, 12, 13, 14.

## Checks

`./dev.sh test` for `Build*`, `Database*`, `Row*`: no failure. Semgrep: no finding in a file run 9 changed. The probe
(`ZzSecurityProbe.cs`) is removed. No full run: the coder's is the gate. Not run: Windows, a memory limit, mutations (the
tester's).
