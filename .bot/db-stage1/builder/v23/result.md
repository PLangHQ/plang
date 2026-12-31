# v23: nothing in codeanalyzer v41 is the builder's

Its finding and its two smaller points are in `Cover`, `variable` and `Validate`, fixed by the coder in 909c1f8b0c.

- The coder's commits since e5a29fb2b touch `PLang/`, `PLang.Tests/` and `Documentation/v0.2/build-checks.md`: no
  teaching, `.goal` or `.pr`.
- The change is what a build refuses, not what the llm is asked. The paths measured in v22 are written by no step as
  paths of its own, so what stands inside them still counts, by the code.
- The coder's gate on 909c1f8b0c: plang 661, none stale. Modules has one red besides the known one,
  `ATimeout_IsTheErrorTheActionsOnErrorSees`, which the coder reports as load.

I built and ran nothing.
