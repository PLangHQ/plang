# v3: run 3, the Builder part (`architect/plan/brief-run-3.md`)

1. `./dev.sh build`, then the keys into `test/.data` (CheckKeys, removed after).
2. Build the eight goals in `test/plan/db/app/type/table/row/`, and only them. Read each `.pr` against its step.
3. A step built wrong: read the whole prompt first; no teaching sentence before that.
4. The coder's two new reds (`StageOnesAnswer_*RendersThePinnedStageTwoQuestions`): read the diff, then re-pin with
   `AcceptTheFixture` if it is only the new word `row`; run the decider fixtures and page goldens.
5. Run the eight tests, then `plang --test`. Summary, report, commit, push.
