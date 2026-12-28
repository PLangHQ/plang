# codeanalyzer — last-answer

**Version:** v1

**What this is:** reviews of the coder's stages on `last-answer`, and a side question: where the Modules suite's
time goes.

**Done:** first answer on the suite (`v1/suite-cost.md`): 693 CPU-s in parallel against 317 one at a time;
schema classes 55 % of test CPU; app births 5–8 %.

**Next:** the parallelism and GC runs on a quiet machine; then each stage's review as its hash arrives. No code
stage has been reviewed yet.

The probes used (a per-test recorder and a birth timer) were throwaway, in a worktree since removed.
