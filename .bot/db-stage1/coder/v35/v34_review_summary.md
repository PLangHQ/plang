# Review of v34 (codeanalyzer, round 1): fail, four findings

1. **Blocks.** `database.IsReady` says one app's setup has run, on an object several apps share. A second app whose setup goal has a
   step more never runs it: `setup/AStepAddedBetween` is red, and an added step that only writes rows is skipped without a word.
2. `like '\%apple\%'` warns `TextNotSaid`, though the step says the text. The handoff was wrong too: the SQL in the `.pr` holds `%apple%`.
3. `AStepAddedBetween` leaves built files under `running/` on every run, and `BuiltGoalWalkTests` walks them.
4. No test fails when the writer loses `module.notes.md` (`properties.template`).
