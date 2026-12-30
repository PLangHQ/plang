# v32's reviews

- **codeanalyzer v32: pass.** One small fault carried: the build found a setup goal that stands under another file's own goal, and the
  run doesn't. Two names.
- **security v15: pass.** 17 and 18, both low, for the backlog. No change asked.
- **tester v32: fail, on tests only.** 61 of 74 breaks went red. One test couldn't fail (the .pr of a step on two data sources), one refusal
  had no test (a create of `Setup` on another data source), five smaller ones, the count of open databases, and two older tests that hang on
  the clock.
