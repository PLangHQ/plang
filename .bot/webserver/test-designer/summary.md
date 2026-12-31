# test-designer: webserver

**Version:** v3, the tests for stage 6 (on the internet). v1 was stage 2, v2 stage 4.

## What this is
A start step with a certificate answers `NotBuiltYet`. These tests say what stage 6 has to do (`brief-tests-6.md`): https, the plain port and `www.`, server names, `proxy`, `origin`, safety headers, a connection limit.

## What was done
- Four plang tests: `start/OneAddress`, `start/SafetyHeaders`, `setting/Proxy`, `setting/Origin` (new in the index). No `.pr`: they are the builder's.
- `start/test-only-certificate.pem` and `test-only-key.pem`: made up for `plang.test`, `www.plang.test`, `localhost`, good until 2126. The only key in the tests.
- Rows 76 to 108 as stubs (`test-plan.md` says where). The seven new classes were built and run: all 112 cases fail. No full sweep; the plang tests weren't run.

## To know
- **`OneAddress` proves the 308, not where it points.** A goal reads a refused answer's status (`%!error.status.code%`), not its headers: tried `%!data!headers`, `%!error!headers`, `%!error.headers%`. The address is rows 82 and 88.
- Row 108 and row 93's cases are stubs; the coder writes the bodies.

## Code example
```plang
- get http://127.0.0.1:%server.http.port%/a/b?x=1, headers Host: "www.plang.test", don't follow redirects, on error call Sent
- assert %status% equals 308
```

## Next
Coder for stage 6; then the builder builds the `.pr` files.
