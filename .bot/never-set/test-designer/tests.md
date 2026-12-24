# never-set — tests

C#: `PLang.Tests/Modules/App/Modules/{variable,modifier}/NeverSet*.cs` — `./dev.sh test NeverSet` gives **203 tests: 193 green, 10 red** on f92326663 (review of stages 2 and 3). Red: J9 (5), J10 (deep write), J11 (2), K1 (refusal's list holds the fault), K8 (held error's list grows). VariableCodeTests.Start_AnUnsetIndexVariable_IsVariableNotFound red too; Start_AnIndexVariableHoldingNothing_IsIndexNotSet added, green. VariableEventsTests.TenThousandDistinctNames now counts its own thread's bytes (bound 450; 133 without a list per name, 770 with).

**Earlier: 189 tests: 186 green, 3 red** on 674828326 (stages 1-3 in). Red now: G6, G7, G8 (list.any's Key). The line below is from 0fedada38 (stage 1 in).

After the stage 1 review: G6/G7 (a method / a shortcut inside an app path's index) red, run twice; G8 (required option) red for list.any's Key (3 calls), green for output.write's Data; G9 (failed read through a method) green, red with `Unreached`'s guard removed; F5 no-FixSuggestion green; K7 (a .pr value its type can't read, in a clause) green, red with the try/catch in `property.Variable` removed. Found: `v: %counter.next().nope%` where next() answers a text succeeds and writes the error object, as JSON, into the text.

On 0fedada38: Red: A16 (12, `NotA` today), A18 (succeeds today), J1, J2, J5 (2), J6 (2) (stage 2), K1, K2 (4), K4, K5, K6 (2) (stage 3). The "Seen" column below is from before stage 1.

After stage 1: A17 green (`NotA: 'items' is a null, not a list`, both actions), F3c is now `%!test%` (green), SecurityFixTests.Template_ABangNameThatIsNotThere_Stops (green, turned around), TimeoutAfterTests.After_ParentCancellation_PropagatesException mended (the events are asked under a live token; class 7/7). The coder's NeverSetClauseTests.ATimeoutsVariable_RemovedByTheAction_StillEndsItsDeadline: kept as is.

Classes: Step (A), Question (B), GoesThrough (C, D), Call (E), OwnName (F, G), Clause (H, K, in `modifier/`), Write (J). "as listed" = the row's Today column held.

| Row | Tests | Today, listed | Seen |
|---|---|---|---|
| A1 program argument | A1_ | red | red (ran) |
| A2 http header | A2_ | red | red (sent) |
| A3 llm model | A3_ | red | red |
| A4 deep in list/dict | A4_ (6 cases) | red | **mixed**: only the http header case is red; output.write (3 shapes), goal.call parameter and variable.set already stop |
| A5 text "user-%id%" | A5_ (4) | red where optional | **mixed**: only assert's Message is red; terminal Input (optional), output.write, set already stop |
| A6 page parameter | A6_ | red | red |
| A7 sub app setting | A7_ (2) | red | red |
| A8 `as %t%` | A8_ | red | red |
| A9 write out | A9_ (2) | check | **green**: already stops |
| A10 first declared | A10_ | red | red (`InvalidInput`) |
| A11 after remove / clear | A11_ (2) | red | red |
| A12 after a loop | A12_ | red | red |
| A13 `%items[i]%` | A13_A15_ (if, argument) | check | red: the `if` stops with `IndexNotSet`, not `VariableNotFound`; the argument is dropped and the program starts |
| A14 `%nme.trim()%` | A13_A15_ (if, argument) | red | red: neither stops |
| A15 `%text.replace("a", %b%)%` | A13_A15_ (if, argument) | check | the `if` is **green** (already stops naming `%b%`); the argument is red |
| B1 if, each operator | B1_ (17) | red | red |
| B2 on the right | B2_ (9) | red | red |
| B3 `> 18` | B3_ | green | green |
| B4 else if, compare | B4_ (2) | red | red |
| B5 assert | B5_ (8) | red | red (4 pass today, 4 fail as AssertionFailed) |
| B6 message names one | B6_ | red | red |
| B7 the fix | B7_ | red | red |
| B8, B9, B10 | B8_–B10_ | green | green |
| C1 | C1_ (6) | green | green |
| C2 | C2_ | green | green |
| C3b | C3b_ | green | green |
| C3, C4 | IfHandlerTests: EqualsNull_AMissingProperty_IsTrue, IsEmpty_AMissingProperty_IsEmpty, Ordering_…, WriteOut_… | green | existing |
| C5–C8, C10 | C5_–C8_, C10_ | green | green |
| C9 | QueryToolTests.Query_ParallelTool_ReadsItsModelSuppliedArgument | green | existing |
| D1 | D1_ (4) | green | green |
| D2 | D2_ | check | green |
| D3–D5 | D3_, D4_D5_ | green | green |
| D6 | OnEventTests.AVariablesSet_BoundBeforeItsFirstSet_ByItsPath_RunsOnTheFirstSet | green | existing |
| D7 | OnEventTests.AtBind_AnItemThatIsNotThere_IsUnreached | green | existing |
| D8 | plang `module/variable/exists/AsksFromTheWords` | red, teaching | not run: needs teaching and .pr |
| E1, E2 | E1_, E2_ | red | red |
| E3 | E3_ | check | **green**: already stops |
| E4 | E4_ | green | green |
| E5 | E5_ (turned around: answers `false`) | green | green |
| E6 | E6_ | red | **green** |
| E7 | removed (row is out: no list can hold a missing field) | | |
| E8 | E8_ | green | green |
| E9 | E9_ | red | red (sees `caller's`) |
| E10 | E10_ in NeverSetCallTests, through an llm query with a mocked model (GoalCallTests.Call_DeclarationRow_NeverBinds removed: the rule it pinned goes away) | check | red: the tool's goal reads the caller's (`caller's`, not `null`) |
| E11 | E11_ | green | green |
| E12 | E12_ (2) | red written, green `%p%` | as listed: the written null gets `none` |
| E13 | E13_ | green | green |
| F1 | F1_ (6) | green | green |
| F2 | F2_ (4) | red | red |
| F3 | F3_ (3) | red | red |
| F3b | F3b_ | check | green |
| F3c | F3c_ | green | green |
| F4 | ErrorInPlayTests.ErrorInPlay_DuringRecovery_IsTheErrorBeingRecovered | green | existing |
| F5 | F5_ (4) | red in if, assert | red in if, assert **and the text**; `set %x% = %!app.nosuch%` already stops |
| F6 | AddedPropertyTests | green | existing |
| F7, F9, F10 | F7_, F9_, F10_ | green | green |
| F8 | F8_ | check | green: already stops |
| G1 | SetTests.Set_OfAShortcut_RunsItsGoalOnce, SystemGoalsLeftAlone | green | existing |
| G2 | RequiredVariableTests.ARequiredVariableThatCallsAMethod_RunsItOnce | green | existing |
| G3, G5 | G3_, G5_ (G5 loads the goal; the full build is the builder's) | green | green |
| G4 | terminal PermissionTests.NamedFoldersHoldingNone_AreRefused_NeverRunFree | green | existing |
| H1, H2 | H1_H2_ (3), H2_ | red | red (not in the list) |
| H3, H4 | H3_, H4_ | green | green |
| H5 | H5_ | red | red (NullReference) |
| H6 | H6_ | red | red (`CacheKeyEmpty`) |
| H7 | H7_ (2) | red | red |
| J1, J2 | J1_, J2_ | red | red |
| J3 | J3_ | check | green |
| J4 | J4_ | green | green (the earlier red was the test reading `x.a` from the store, which takes whole names only) |
| J5, J6 | J5_ (2), J6_ (2) | red | red |
| J7 | BirthTests | green | existing |
| J8 | J8_ | green | green |
| K1, K2 | K1_, K2_ (4) | red | red (NullReference) |
| K3 | K3_ | green | green |
| K4, K5, K6 | K4_, K5_, K6_ (2) | red | red |

## Added (mine)

| Test | Seen |
|---|---|
| Added_ABodyThatRuns_StopsOnOneNeverSet | green |
| Added_ALoopOverOneNeverSet_Stops | red |
| Added_TheStepsOnError_TakesIt | green |
| Added_AnEventsCallNamingOneNeverSet_FailsItsStep | red |
| Added_InsideTheRecovery_TheClausesStopIsTheErrorInPlay | red |

## Tests turned around (C#), run

Red now, green when the rule lands: ReturnTests.AParameterNamingAVariableNeverSet_{FailsTheCall,DoesNotStartTheCallee}; CacheWrapTests.ANamedKey…(missing); CurrentNodeTests.{Dot_WithNothingInside_IsNull, Error_WithNoneInPlay_HasNoCurrent}; AppEventTests.OutsideOne_IsNull; CollectedTypeTests.Current_WithNothingInside_IsNull; SystemShortcutTests.WithNoneInPlay_AUseIsNull_AndATextPrintsNothing (3).

Green now: AssertTests.AVariableSetToNull_IsNull; IfHandlerTests.IsEmpty_AVariableSetToNull_IsEmpty; RunActionTests.Run_FreshAppPerTest…; ConceptSettingTests.GoalsTypeNamesNoSettings_ItsListDoes (now asked inside a running goal).

## Plang: not run, needs .pr

New (`test/plan/never-set/`): start.goal; module/condition/if/NeverSetStops; module/assert/isNull/NeverSetStops; module/goal/call/NeverSetParameterStops; module/output/write/NoErrorPrintsNothing; module/variable/set/DefaultThenAsk; module/variable/exists/AsksFromTheWords (teaching).

Words changed (`test/`): app/actor/OneDoorToAnActor; app/callstack/ErrorVarIsNullOutsideHandler; app/data/operator/IsType; module/callback/errorcallbackoutsidehandler/Start; module/channel/set/CallbackWriteReachesTheCaller; module/channel/set/explicitactor/Start; module/condition/if/MissingIsEmpty; module/file/exists/IfExists; module/goal/call/ParameterEndsWithTheCall; module/loop/foreach/LoopItemEndsWithTheLoop; module/math/OverflowPromoteWidens; module/test/run/_isolation/BIsolationProbe.fixture; module/variable/scoping/VariableScoping; plan/kind-is-type/app/type/item/JsonIsItemsKind.

Words kept, rebuild only: app/type/text/TextForEachDoesNotIterateChars; module/loop/foreach/dictionary; module/variable/op/VariableOps (built as a compare).
