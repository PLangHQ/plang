# Reviews of v13

- **tester v13: FAIL, tests only.** Seven guards could be broken with all 214 js tests green: two major (a failed action stops the submit; a `before` that throws stops what the browser does itself), five minor. No wrong behaviour found.
- **codeanalyzer v12: PASS.** One nit: `before` is a list of errors named for when it was taken; `error` fits.
- **security v4: PASS.** One medium (a waiting `before` on a click can't stop a submit button), two low.
