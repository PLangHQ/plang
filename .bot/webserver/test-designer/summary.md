# test-designer: webserver

**Version:** v2, the tests for stage 4 (files). v1 was stage 2.

## What this is
`add static route` is taught and builds, and its action answers `NotBuiltYet`. These tests say what stage 4 has to do (`brief-tests-4.md`).

## What was done
- Seven plang tests: the six under `Files` and `module/output/write/APart`, which is new in the index. No `.pr`: they are the builder's.
- Rows 49 to 75 as stubs (`test-plan.md` says where). The four new classes were built and run: all 122 cases fail. No full sweep; the plang tests weren't run.
- Fixtures: beside each test, in a `site/` folder, and `test/.well-known/webserver.txt`.

## To know
- **Addresses in the plang tests are long** (`/plan/webserver/module/route/static/site/css/**`, not `/css/**`): a test's app has `test/` as its root. They change when the tests move to the concept tree.
- `.data/` is git-ignored, so `NeverAGoal` makes its own file in `site/.data/` with a `save` step.
- `Cache` assumes the builder writes `cache 1 year` as 365 days (a duration has no year).

## Code example
```plang
- add static route "/plan/webserver/module/route/static/site/css/**"
- get http://127.0.0.1:%server.port%/plan/webserver/module/route/static/site/page.txt, on error call Refused
- assert %status% equals 404
```

## Not ruled, so not tested
- The case of a file's name: `%!user.path%` keeps the case asked and compares ignoring it. Is `/img/logo.png` the file `Logo.PNG`?
- A name stored decomposed on disk (`é` as two characters): the address is composed, so it may not be found.
- A named pipe or a device in a served folder.

## Next
Coder for stage 4; then the builder builds the `.pr` files.
