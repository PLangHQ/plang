# codeanalyzer v30: the fix for v29 (329460e34, run 8)

1. Read the diff and the touched files whole; passes 1 to 5.
2. Probe the base `setting.Set` for every option that is a setting, and whether any option holds members without being one.
3. Cost of counting the open databases at each open (the coder didn't measure it).
4. Bench, the parts the diff touches, against v29's rows.
