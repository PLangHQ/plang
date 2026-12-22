# identity — docs v16

1. User docs: permission (new module page), the trust pages, settings, identity, signing, callback, llm.
2. Developer docs: the auditor's two lists (v1 finding 5, v2 "For docs"); `filesystem-permission.md` written from what holds.
3. CLAUDE.md: the four proposals and stale lines.
4. Teaching (`os/system/**/*.md`): listed to the architect for plang-builder, not edited.
5. After the architect's last hash: merge into `runtime2` with a merge commit, check the trees match, push.

## Proposals

| Proposal | Decision | Reason |
|---|---|---|
| No `Async` in a name | apply | Ingi's words; future code copies today's names |
| Settings from the command line | apply, with `--test` turning on like the others | decisions 109, 110; refusals run |
| `--test.list` | apply | decision 113; ran `--test.list=module/math` |
| A test runs as close to a real run as it can | apply | decision 180 |

Plan files (`path-polymorphism-plan.md`, `todos.md`, others) stay as history.
