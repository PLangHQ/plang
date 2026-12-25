# sensitive 58, 59, 48, `Send` and `Pastes` (to cf38d3802): MAJOR ISSUES

59 holds. 58 and 48 do what they say. `Send` has a way past its judging, and relaying a large dict costs about 60
times what it did before the branch.

Stage 2's senders, 45, 64, 41, 49 and the look (31c38d044) are the next report.

## Run by me
- Sweep at a02765889: 71 red of 2687 in Modules (stage 2's tests by name, and the teaching file); the other suites
  green. Not rerun at cf38d3802.
- Every action with nothing given and with a required option left out.
- The same operations on received, unopened values, on runtime2 and the branch.
- `Send` probes, again at 4de304de1.
- The join and the relay, on the parent of stage 0, along the branch and at 4de304de1.

## Findings

### Pattern 12 (one question, one answer)

**1. High: `Send` judges one value and writes another** (`View.cs`, `send.Judge` then `named`).
`Judge` reads each variable, the writer reads it again, and `named` writes any secret it meets, at any depth.
```
set %forms% = [%form%, "plain"]          / %form% is {"p": %password%}
send %forms.random%                      / 200 sends: 49 had the password in clear, 97 stopped, 54 sent "plain"
```
Any hop that answers differently the second time does it, and so can a write by a parallel task between the two
reads. Root fix: what was judged is what is written (settle once and hand the writer those values), not a second read.

### Pattern 1 (a view and its tags decide what is written)

**2. High: relaying a received dict** (52's bench). 20,000 small records; decode and write, medians:

| head | message | allocated | time |
|---|---|---|---|
| parent of 589ad3b92 (stage 0) | 1,256 KB | 10 MB | 50 ms |
| 589ad3b92 to 4df1ca7c9 | 5,436 KB | 43 MB | 180-550 ms |
| a02765889 (`Send`, `Pastes`) | 5,436 KB | 699 MB | 2.8 s |
| 4de304de1 | 5,436 KB | 596 MB | 2.3 s |

Two steps:
- `Out.Pastes` now looks through the slice before pasting it: the write alone goes from 11 MB to 563-666 MB, about
  100 bytes per byte of message. 57 says it is looked into once; this is far more than one reading.
- Stage 0 (below, finding 3).

Time under load 2-24 is rough; the bytes repeat to within 1%.

**3. High: since stage 0, plang sends a dict 4.3x larger** (589ad3b92). A dict written as a literal, or held in a
variable set from one:
```
before: {"a":{"id":1,"name":"x","tags":["a",null]}}
since:  {"a":{"type":{"name":"dict"},"value":{"id":{"type":{"name":"number","kind":"long"},"value":1},"name":{"type":{"name":"text"},"value":"x"},...
```
The variable's bytes were pasted; now they are read and every nested value is written as a `{type, value}` row. It
is what goes to another plang and is signed. No test or golden went red. If 31 meant this, I couldn't find it said.

**4. Medium: a `where` that arrived is refused** (589ad3b92). `list.query(List=%list%, Query=%q.wh%)`, `q` received:
runtime2 filters; the branch answers `QueryInvalid: a condition is {field, op, value} ... not dict`. A nested part
nobody opened is asked `is dict`. A received `{group}` works, and a `{field: %q.where.field%}` works (both better
than runtime2). `{order: %q.order%}` is broken on both.

### Other

**5. Low: a hidden secret sent as `text/plain` throws out of `Encode`** instead of answering `SecretHidden`
(`text/this.cs`, only `Judge` is inside the try). As json, `{"a": %whole%}` answers the error after `{ "a": ` is
already in the stream.

**6. Low: two rows were dropped from `TakingAKeyAway`** (4df1ca7c9, `SensitiveKeyTests.cs`): a null as a key is
refused, and `variable.remove` keeps the key. The old test passes 14 of 14 at a02765889, and nothing else pins them.

**7. Low, older: `[IsNotNull]` is a second answer to "not given"** (`Emission/Action/this.cs:229`): it answers
`ValueRequired` before `Resolve` can say `MissingRequiredProperty`, and asks the step's row only, so a setting
can't give such an option.

**8. Low: a dict's and a list's text differ from runtime2's** (58): `none: null` for `none: `, `true` for `True`,
`[null]` for `[]`.

## The questions
- **59:** with a required option left out, no action answers ok or crashes. It is refused with
  `MissingRequiredProperty`, or `ValueRequired` (finding 7).
- **58:** two received dicts that differ in an unopened part differ in join, group and contracts (the new tests,
  and my probe). The join of 2,000 dicts is 3.6 MB against runtime2's 1.8 MB, in my shape.
- **48:** the changed rows only differ in how they read; each expects what it did.
- **Past the judging:** finding 1. A named secret, a list in a dict, a variable holding a variable, and a value with
  no variables behave as the tests say. `named` is private and only `send.Judge` hands it out.
- **A hidden secret:** never sent in clear or as `****` (finding 5 is how it says no).
- **63:** the plain null is fixed. Before it, this branch wrote a received null as `{"value":null}`, and
  `"%a.tags%|%a.none%"` failed to read. runtime2 writes a bare null, so only rows written on this branch carry the
  record form. A sign-and-verify of a row written before the change: not run.
