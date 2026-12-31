# v9: run 5, the Builder part (`brief-run-5.md`)

1. `ContainsInWords` gets a step that looks for `Apple`.
2. `./dev.sh build`; build the thirteen tests and `ContainsInWords` uncached. Read every `.pr` step.
3. A step built wrong: read the whole prompt first, then fix teaching. Count first-answer right, wrong action apart.
4. Run the tests, then `plang --test`; decider fixtures and page goldens if teaching changes. Commit, push.
