# codeanalyzer v14: webserver stage 6

Judge 54298e8e90 (code: 5236b924c, builder's .pr after it). Base: 460e1f79a (runtime2 merged in), with 7e378773d
(stage 4's leftovers) in the diff.

1. The touched files, whole: is a name, a proxy, an origin judged once; does the certificate answer for itself;
   what is made per connection that could be made once. OBP 1a, 1b, then simplification, behaviour, deletion.
2. Probes for what reading raises (throwaway, deleted).
3. Bench birth and request: HEAD against the merge commit and the last row (036c9c614). Held memory over https.
4. The stage's C# and plang tests.
