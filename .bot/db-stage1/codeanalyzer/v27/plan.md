# v27 plan: run 7's end, fourth round (HEAD 952d81059, against v26's 95dd830f6)

The change since v26 is one test. Check that the diff is only that, that the test goes red without `Make`'s look and green
with it (build, class run, announced mutation, revert), and that it says what it shows. Production unchanged, so no bench.
