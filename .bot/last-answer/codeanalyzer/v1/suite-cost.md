# Where the Modules suite's time goes — first answer

On `runtime2` at `fd2306a4c` (after the permission-gate merge; 6230 tests). The 137 s figure was
`3911f1222`, before it. 4 cores, 8 threads. Numbers only, no changes.

## The whole run

| | wall | process CPU |
|---|---|---|
| as `dev.sh` runs it (parallel) | 159 s | **693 CPU-s** |
| one test at a time | 433 s | **317 CPU-s** |

**The same work costs 2.2× the CPU when run in parallel.** Some of that is two threads sharing a core; how much
is the runtime (GC, locks, too many tests at once) is not measured yet.

Of the 317 CPU-s, 224 were spent inside tests and 93 outside (start, discovery, class hooks, and whatever the
per-test recorder didn't see; not broken down). Everything below is from the one-at-a-time run.

## Classes by CPU seconds

| class | tests | CPU s | wall s |
|---|---|---|---|
| SchemaWholeTests | 50 | 16.8 | 19.5 |
| GateHeldFolderTests | 16 | 15.7 | 9.7 |
| SchemaUncheckedTests | 39 | 15.2 | 44.6 |
| SchemaStoredTests | 343 | 13.4 | 12.9 |
| SchemaRuleOverRandomTests | 15 | 11.5 | 17.7 |
| GatePlaceAnswerTests | 9 | 10.3 | 3.4 |
| GateNewFileTests | 5 | 9.9 | 11.5 |
| RefusedAnswerBuildTests | 31 | 9.9 | 9.2 |
| SchemaSharedTests | 44 | 8.4 | 38.6 |
| SchemaRefTests | 32 | 8.1 | 20.5 |
| SchemaChainTests | 45 | 6.2 | 17.4 |
| SchemaBuildTests | 112 | 5.4 | 9.8 |
| BuiltGoalWalkTests | 1 | 4.2 | 3.8 |
| SchemaAddressTests | 211 | 3.7 | 3.6 |
| SchemaSelfAskingTests | 14 | 3.4 | 16.1 |
| SchemaSelfTests | 17 | 3.1 | 12.5 |
| SchemaWriteTests | 97 | 3.0 | 7.3 |
| ProgramTests | 12 | 2.8 | 2.3 |
| PermissionCheckTests | 54 | 2.8 | 53.7 |
| GatePlaceTests | 33 | 2.8 | 12.2 |

* **Schema** (66 classes, by folder or name): 2715 tests, **122 CPU-s**, 55 % of the tests' CPU.
* **Gate** (17 classes): 248 tests, 47 CPU-s.
* Where wall is far above CPU: `PermissionCheck` sleeps; `SchemaUnchecked`, `SchemaShared` and the like **wait on a
  child process**. `SchemaFixture.Alone` starts the test binary again to run one `[Explicit]` test. About 64 of
  those run (the record has 6294 rows for 6230 tests); their rows are in the table above. Starting one costs about
  1.5 CPU-s (measured on a loaded machine), so they are most of the 93 CPU-s "outside tests".

## One ordinary test

* **Median 5 ms CPU** (mean 36; 90th percentile 38).
* **63 tests (1 %) are half of all test CPU** (109 of 224 s); 5 % are three quarters.

| an app, born and disposed (200 of each) | CPU | allocated |
|---|---|---|
| `Root.App` | 14–24 ms | 2.2 MB |
| `Parent.App` (a sub app of the process's one root) | 0.1 ms | 43 KB |

* A test makes: 768 roots and 3228 sub apps over the run. **Births are 11–18 CPU-s, 5–8 % of the tests' CPU.**
* Types and catalog: listing the module catalog adds nothing measurable to either birth; System's identity adds
  0.5 ms to a sub app. (The catalog's teaching files and rendered pages were not measured apart.)
* The rest, about 200 CPU-s, is the tests themselves.
* **What could be shared** is shared already where a test uses `Parent.App`. A test on `Root.App` that doesn't
  need a root could use it; that is at most 11–18 of 317 CPU-s, and which of them need a root is not checked.

## What I'd change first

1. **How the suite runs in parallel** (693 against 317 CPU-s). A cap on tests at once and the GC settings need
   no code. **What it saves is not known**: those runs were stopped for the test designer. They are next.
2. **The 63 tests that are half the CPU.** Sweeps and race counts (`S838_Sweep_Inside` 8.3 s, the two
   four-reader races 5.7 and 4.5 s, `NoBuiltGoalIsRefused` 4.2 s, no-overwrite 3–4 s each). Saving not measured.
3. Not births: too small to be a third.

## Seen on the way

`TheNonce_IsRememberedForTheWindow` fails when the suite runs one test at a time and passes in parallel.
`ATeachingFileThatCantBeRead…` fails both ways. Causes not looked at.

## The 63 tests that are half the CPU

From the one-at-a-time run. 63 rows are 47 test methods (a method with arguments has several), 110 CPU-s. "child
`X`" is the `[Explicit]` test run in a process of its own: the seconds are that test's, and starting its process
comes on top. Cut the test named first.

| what makes it slow | CPU s |
|---|---|
| race (a fixed number of tries) | 36 |
| size (deep or many rows, much of it byte and time pins) | 25 |
| GC loop | 24 |
| sweep (random files, many shapes) | 24 |
| one build and run | 1 |

**The GC loops are slow only because they run inside the suite.** `S212r_ASubAppThatReadAValue_IsNotHeld` is about
115 ms a case alone and 1.5 s in the full run: each forced full collection pays for everything the process still
holds. What holds it is not checked. One lead: every `Parent.App` hangs on a parent that is never disposed, and
many tests don't dispose theirs.

| # | test (class) | in the 63 | CPU s | what makes it slow |
|---|---|---|---|---|
| 1 | `S212r_ASubAppThatReadAValue_IsNotHeld` (SchemaWhole) | 7 | 10.4 | GC loop: full collections until an object is gone; each is slow in the suite's big heap |
| 2 | `WithoutOverwrite_AFileAnotherProgramPutsThere_IsNeverReplaced` (GateNewFile) | 3 | 9.7 | race: a fixed number of tries (3,000; 500 enough) |
| 3 | `S838_AWrongValue_IsTakenByNoShape` (SchemaUnchecked), child `S838_Sweep_Inside` | 1 | 8.3 | sweep: 32 schema shapes, each wrong at the bottom |
| 4 | `S537_ARowTakenOut_HoldsNeitherTheValue_NorARowSomebodyRead` (SchemaStored) | 4 | 6.2 | GC loop: full collections until an object is gone; each is slow in the suite's big heap |
| 5 | `AFileReplacedByFourWriters_WhileFourRead_RefusesNobody_AndEachReadIsOneVersion` (GatePlaceAnswer) | 1 | 5.7 | race: a fixed number of tries (2,000; 200 enough) |
| 6 | `WhileTheFolderIsSwapped_NothingNew_IsInTheOthers` (GateHeldFolder) | 3 | 5.0 | race: a fixed number of tries (1,000; keep) |
| 7 | `AFileRenamedAwayAndPutBack_WhileFourReadAndOneAppends_IsNeverAMovedPlace` (GatePlaceAnswer) | 1 | 4.5 | race: a fixed number of tries (4,000; 400 enough) |
| 8 | `NoBuiltGoalIsRefused` (BuiltGoalWalk) | 1 | 4.2 | sweep: every built goal in the repo (grows with the repo) |
| 9 | `WhileTheFolderIsSwapped_TheOthersFiles_AreAllThere_AfterEveryTry` (GateHeldFolder) | 2 | 4.1 | race: a fixed number of tries (1,000; keep) |
| 10 | `WhileTheFolderIsSwapped_WhatIsToldOfAFile_IsOfTheFoldersOwn` (GateHeldFolder) | 2 | 3.2 | race: a fixed number of tries (1,000; keep) |
| 11 | `S219b_Durations_TakeSeconds` (SchemaRef), child `Alone_ChosenDurations` | 1 | 3.0 | size: times 100,000 chosen values against ordinary ones |
| 12 | `Start_TakesAnInputLargerThanAPipe_WhileItsOutputIsRead` (Program) | 1 | 2.7 | size: 340 KB through a started program |
| 13 | `S531_OverRandomFiles_EachTypeAValueMayHave_IsTheSameReadBack` (SchemaRuleOverRandom) | 1 | 2.5 | sweep: random files or many shapes (27 files) |
| 14 | `S834_Properties2000Deep_Read_AndAValueIsMadeAndWritten` (SchemaChain), child `S834_Fields_Inside` | 1 | 2.3 | size: 2,000 deep |
| 15 | `S212k_RowsThatUseMoreThanAThousandSetsOfParts_AreEachMade` (SchemaWhole) | 1 | 2.1 | size: 2,000 rows, 2,000 sets of parts |
| 16 | `S529_WhichPartsApply_IsSettledOnce_HoweverManyTimesTheFormIsAsked` (SchemaStored) | 1 | 2.1 | size: measures bytes over many rows (1,000 and 10,000) |
| 17 | `S834_AChain2000Deep_IsRefused_AndCaught` (SchemaChain), child `S834_Refused_Inside` | 2 | 1.8 | size: 2,000 deep |
| 18 | `S45ac_TenThousandDeep_Stops_AndTheProcessLives` (SchemaHeldType), child `Alone_TenThousandDeep` | 1 | 1.7 | size: 10,000 deep |
| 19 | `ABindingGoesWithItsApp` (Hold) | 1 | 1.7 | GC loop: full collections until an object is gone; each is slow in the suite's big heap |
| 20 | `WhileTheFolderIsSwapped_AListing_NeverNamesTheOthersFiles` (GateHeldFolder) | 1 | 1.6 | race: a fixed number of tries (1,000; keep) |
| 21 | `ANonceWithNoEnd_LetsItsReaderGo` (SignedFile) | 1 | 1.6 | GC loop: full collections until an object is gone; each is slow in the suite's big heap |
| 22 | `WhileTheFolderIsSwapped_AListingOfAFile_NeverSaysTheOtherHoldsOne` (GateHeldFolder) | 1 | 1.5 | race: a fixed number of tries (1,000; keep) |
| 23 | `S212r_ASubAppThatReadADefaultFirst_IsNotHeld_AndTheDefaultIsStillGiven` (SchemaWhole) | 1 | 1.5 | GC loop: full collections until an object is gone; each is slow in the suite's big heap |
| 24 | `S212r_ASubAppThatReadAFileWithNoDefault_IsNotHeld` (SchemaWhole) | 1 | 1.4 | GC loop: full collections until an object is gone; each is slow in the suite's big heap |
| 25 | `S308j_ANumberWrittenToAListOfNumber_CostsWhatItDoesInAPlainList` (SchemaWrite), child `Alone_BytesOfAWrite` | 1 | 1.4 | size: measures bytes over many rows |
| 26 | `S834_AChain2000Deep_StopsTheBuild` (SchemaChainBuild), child `S834_Build_Inside` | 1 | 1.2 | size: 2,000 deep |
| 27 | `S529_WhichPartsApply_IsSettledOnce_HoweverManyRowsAreAsked` (SchemaStored) | 1 | 1.2 | size: measures bytes over many rows (1,000 and 10,000) |
| 28 | `S531_EachTypeAValueHas_KeptAndOpened_IsThatType` (SchemaRuleOverRandom) | 1 | 1.2 | sweep: random files or many shapes (150 files) |
| 29 | `S544_FilesThatNameThemselves_AWriteKeepsWhatAsWouldKeep` (SchemaRuleOverRandom), child `S544_Write_Inside` | 1 | 1.1 | sweep: random files or many shapes (60 files) |
| 30 | `S212z_MadeAgainOfWhatWasMade_AValueIsTheSame` (SchemaRuleOverRandom) | 1 | 1.1 | sweep: random files or many shapes (150 files) |
| 31 | `S308n_AListWrittenWhereAPartSaysMore_CostsCloseToWhereTheFileSaysIt` (SchemaWrite), child `Alone_BytesOfAListWritten` | 1 | 1.0 | size: measures bytes over many rows (1,000) |
| 32 | `S219b_Doubles_TakeSeconds` (SchemaRef), child `Alone_ChosenDoubles` | 1 | 1.0 | size: times 100,000 chosen values against ordinary ones |
| 33 | `S544_FilesThatNameThemselves_MadeAgainOfWhatWasMade_AValueIsTheSame` (SchemaRuleOverRandom), child `S544_MadeAgain_Inside` | 1 | 0.9 | sweep: random files or many shapes (60 files) |
| 34 | `S219b_WholeNumbers_TakeSeconds` (SchemaRef), child `Alone_ChosenWholeNumbers` | 1 | 0.9 | size: times 100,000 chosen values against ordinary ones |
| 35 | `S308p_AWriteThatIsTaken_HasEachPlaceSentThatAnyPartNames` (SchemaRuleOverRandom) | 1 | 0.9 | sweep: random files or many shapes (60 files) |
| 36 | `S219b_Dates_TakeSeconds` (SchemaRef), child `Alone_ChosenDates` | 1 | 0.9 | size: times 100,000 chosen values against ordinary ones |
| 37 | `S838_AnAnswerOfSecuritysSize_Stops` (SchemaLlm), child `S838_AnAnswerOfSecuritysSize_Inside` | 1 | 0.8 | size: an answer nested 58 deep, 54 nots |
| 38 | `S546_FiftyChecksAtOnce_EachAnswersAsItDoesAlone` (SchemaShared), child `AtOnce_SecuritysList` | 1 | 0.8 | sweep: fifty checks at once |
| 39 | `ASendOfARecord_LeavesNothingOfItsViewBehind` (SensitiveReadOnce) | 1 | 0.8 | GC loop: full collections until an object is gone; each is slow in the suite's big heap |
| 40 | `AValueWithNoEndInSight_IsRefused` (Look) | 1 | 0.8 | size: 1,500 deep, allocates 1.1 GB |
| 41 | `S531_EachWholeThatIsAnOption_KeptAndOpened_IsThatType` (SchemaRuleOverRandom) | 1 | 0.8 | sweep: random files or many shapes (60 files) |
| 42 | `ManyFirstRequestsAtOnce_ThroughOneProvider_AllAnswer` (FirstRequests) | 1 | 0.8 | race: 20 rounds of 64 requests |
| 43 | `S212aa_WhatIsMade_HasEachNameSentThatAConditionAskedOfItNames` (SchemaRuleOverRandom) | 1 | 0.8 | sweep: random files or many shapes (150 files) |
| 44 | `S308o_AWrite_KeepsWhatAsWouldKeepOfTheWholeWithItIn` (SchemaRuleOverRandom) | 1 | 0.8 | sweep: random files or many shapes (60 files) |
| 45 | `ASortInABodyOrARecovery_WritesBack_UnlessItsAnswerIsTaken` (RefusedAnswerBuild) | 1 | 0.7 | a whole build and a run of one goal |
| 46 | `S212r_ASubAppThatReadNoSchema_IsNotHeld` (SchemaWhole) | 1 | 0.7 | GC loop: full collections until an object is gone; each is slow in the suite's big heap |
| 47 | `S546_FiftyChecksAtOnce_EachAnswersAsItDoesAlone` (SchemaShared), child `AtOnce_IfThenElse` | 1 | 0.7 | sweep: fifty checks at once |


**Also on the list:** `ArrivedSignatureTests.TheNonce_IsRememberedForTheWindow` (milliseconds, not slow). Red when
tests run one at a time: it expects `Expired` and gets `NonceReplay` (`ArrivedSignatureTests.cs:193`). Its window
is 1 ms and nothing waits for it to pass, so likely a race the parallel run's slowness hides. Not confirmed.
