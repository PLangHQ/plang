# Tester v14: db-stage1 run 4, after the v13 fail

Judge d304f789c (coder v14, builder v8). Only two C# test files changed since aebbc4418; the gate is the coder's
(v14, 44afba8dc, only `.bot/` since). So: db classes and `plan/db` here, break the three v13 findings again, and break
what v13 did not.
