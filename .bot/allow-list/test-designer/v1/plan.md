# allow-list: tests

- plang rows 1-6: `test/plan/allow-list/`, one goal each, in words.
- C# rows 7-14: `PLang.Tests/Modules/App/Modules/goal/AllowListTests.cs`, steps in formal (`Allow=[…]`), run as a
  `.pr` is read. A refusal is: the step fails, the goal didn't run, the message says `allow` or names the goal. No key.
- One added: a goal value (`%g%`) that isn't the listed one.
- Nothing is run until the architect writes: the machine is taken.
