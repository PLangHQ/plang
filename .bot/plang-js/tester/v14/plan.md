# tester v14: plan

v13's FAIL was tests only. The change since `aa0e81c4a7` is tests for the seven findings and a rename in the js.

- Build, run `PLang.Tests.Js` whole, then the three changed classes 20 times.
- Break the built js once for each of the seven findings; each new or changed test must go red.
- The full gate is not repeated: the coder ran it on `f654c2779d` and no code changed since.
