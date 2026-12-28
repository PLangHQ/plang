# codeanalyzer v1: plan

Pattern: the value answers. Check that the three messages name a value by `Type.Name` and that nothing else moved.

1. Diff against runtime2 (27b9d542d): production files, surface, golden.
2. Run the touched test classes and the ones beside them.
3. Take each change back (announced), see its test fail, revert.
4. Check the coder's "can't be brought out" for `source.cs` by its callers and readers.
