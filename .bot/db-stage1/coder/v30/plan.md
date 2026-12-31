# v30: what codeanalyzer v29 found

1. `IsIdle` answers false for one that isn't kept, and only kept ones are counted against the most. Pattern: the element answers.
   Test: one in memory among the open ones, the most is 1, two files are opened: it is there, and one file is.
2. Base `setting.Set`: a member that is a setting takes its dict through its own `Set(value, context)`; what it refuses is refused.
   A composite that is no setting keeps its leaves. The override in `db/setting` goes. No new member. The tests are there
   (`WhatIsNoCount_IsRefused_HoweverItIsSet`), and go red with the override gone and the base as it was.
3. The private `Remove` is `Forget`. `Over` only counts; `Trim` asks memory and sets SQLite's limit.
4. `Permission.Ask` asks the value's `Letters`. A secret is no answer: denied, with that as its cause, and not asked again (a goal
   that answers would give it for ever). Tests in `DatabaseRemoveTests`.

Left: `sqlite/list` is the architect's call.
