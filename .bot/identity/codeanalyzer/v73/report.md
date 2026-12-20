# codeanalyzer v73 — identity-immutable 370177837 (v71 three), eaa4b9249 (decision 163)

Verdict: **PASS**. C#: GoalCallResolutionTests 15, BirthTests 29, GoalsTests 20, CallFindsItsAppTests 4, PlatformStoryProbeTests 9, PrPipelineTests 9, all green.

## Mutations (announced, reverted, tree clean)
- "read anywhere" back (`Goal(goal, Found.Goals)` for a non-address name): red: `AName_AnswersTheSame_WhateverWasReadBefore`, `SlashName_IsTheFolderAndTheName_NeverAnyGoalOfThatName`, `Find_SameNameInTwoFolders_IsEachFoldersOwn`. BirthTests, PlatformStory and CallFindsItsApp stayed green: PlatformStory C/D/E now name `/Record`, so they no longer guard a bare name falling through (that claim is the new pins' now).
- Ancestor walk back: the first try looked only among goals already read, nothing red (the new pins have their goals on disk, not read). Walking on disk, as the old `Open` did: red: `AFolderInAName_IsUnderTheCallersFolder_NeverAnAncestors`, `AFolderAtTheRoot_IsNotNamedFromASubfolder_ItsAddressIs`. Pinned for the disk walk; a walk over read goals only is unpinned (nit; it would need a read goal in an ancestor's sibling folder).

## Changed tests, none weakened
- `Find_SameNameInTwoFolders_TheLastRead` → `…IsEachFoldersOwn`: the bare name is now null, `b/Helper` finds the later: a claim that moved, with a stronger one added.
- `SlashName_Resolved_ByCallerAncestorWalk` / `…ByRootRelative…`: flipped to their 163 opposites with the address asserted found beside (`/system/builder/BuildStep/Start`, `/orders/Foo`) and the error key + folder-naming message asserted.
- PrPipeline/CallFindsItsApp/PlatformStory: the call names the goal by its address or folder; each keeps its claim (the maker's call resolves in the maker's app; an app's system/ copy is its own). E un-skipped. Five new pins, each with a hole in its opposite (found by address, not found bare).

## Find
- Signature unchanged (`Find(string, goal.@this? caller = null, CancellationToken)`, line untouched in the diff): golden stays.
- Cost: no walk past what the answer needs. Chain (caller's own chain, as before); then one `Found.In(folder)` (per folder, kept, built once per find-set) and its `Goal` scan over that folder's goals only; `Place` loop over at most two places. The old "any goal read" O(all goals) scan and the ancestor disk walk (an Exists per level) are gone, so a miss costs one Exists, not one per ancestor. `AGoalFoundAgain_ReadsTheKeptGoals` green (< 2,100).
- Nit: each find resolves `Path.Resolve("/", context)` or the folder again (a new path per find); the found-set is the kept thing, the folder is not. Inside the bound.
- Pattern 12: `Goal(name, goals)` still answers by name, else by a root goal's file stem: two answers to one question, pre-existing and now in one folder.

## 370177837
- sub-vs-maker pin: user false, sub-system true, maker user/system true: the setting probe made a test. Good.
- Edit one constructor `(at, out, row = null, rows = null)`: both optional, so neither given is "one null row" silently (nit: two optionals for one choice; a `rows:` caller and a row caller are told apart by the name only).
- Setting.Set comment: says the answer is where the rebuild stops; true to the code.
- Guard comment: says why the guard doesn't open the slot (typed slot converts and keeps the failure): answers my v72 untested caveat.
