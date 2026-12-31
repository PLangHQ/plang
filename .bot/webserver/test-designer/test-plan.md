# webserver stage 2: where each row is tested

C# under `PLang.Tests/`; `W` = `Modules/App/Modules/webserver/`.

| Rows | File | Kind |
|---|---|---|
| 1 to 9 | `W AddressTests.cs` | stubs |
| 10 to 18 | `W StartStopTests.cs` | stubs |
| 19 to 26 | `W IncomingTests.cs` | stubs |
| 27 to 29 | `W CallerTests.cs` | stubs |
| 30 to 36 | `W AnswerTests.cs` | stubs |
| 37 to 40 | `W ErrorTests.cs` | stubs |
| 41 to 43, 45 | `W BetweenRequestsTests.cs` | stubs |
| 44 | `Data/App/Core/SubAppSettingTests.cs` | real, red |
| 46 | `Runtime/App/Goals/LoaderAsksTests.cs` | real, red |
| 47 | `Data/App/Core/CalledGoalChangedTests.cs` | real, red |
| 48 | `Modules/App/Modules/event/OnEventTests.cs` | real, red |

plang: the 30 `.test.goal` files under `test/plan/webserver/`, one for each row under `Answers`.

# webserver stage 4: where each row is tested

`W` = `PLang.Tests/Modules/App/Modules/webserver/`. All are stubs.

| Rows | File |
|---|---|
| 49 to 52 | `W StaticRouteTests.cs` |
| 53 to 57 | `W NeverSentTests.cs` |
| 58 to 68 | `W FileSentTests.cs` |
| 69 to 75 | `W FileEventTests.cs` |

plang: the six tests under `Files` in `test/plan/webserver/start.goal`, and `module/output/write/APart`.

# webserver stage 6: where each row is tested

`W` = `PLang.Tests/Modules/App/Modules/webserver/`. All are stubs.

| Rows | File |
|---|---|
| 76 to 81 | `W CertificateTests.cs` |
| 82 to 88 | `W PlainPortTests.cs` |
| 89 to 91 | `W ServerNameTests.cs` |
| 92 to 96 | `W ProxyTests.cs` |
| 97 to 103 | `W OriginTests.cs` |
| 104 to 106 | `W SafetyHeaderTests.cs` |
| 107, 108 | `W ConnectionTests.cs` |

plang: the four tests under `Internet` in `test/plan/webserver/start.goal`.

# webserver stage 7: where each row is tested

`W` = `PLang.Tests/Modules/App/Modules/webserver/`. All are stubs.

| Rows | File |
|---|---|
| 109 to 119 | `W SetupAgainTests.cs` |
| 120 to 128 | `W MetricTests.cs` |
| 129 to 134 | `W ConcurrentTests.cs` |
| 135 to 138 | `W InternetRulingTests.cs` |

plang: `metric/CountsAndTimes`, `setting/APageSeesIt`, `setting/Concurrent` under `test/plan/webserver/module/webserver/`.
`on/cache/TwoRequestsOneRun` has no test: it waits for Ingi.

# webserver stage 8: where each row is tested

`P` = `PLang.Tests/Modules/App/Modules/`. All are stubs.

| Rows | File |
|---|---|
| 147 to 158 | `P event/CancelTests.cs` |
| 159 to 163 | `P webserver/GuardStatusTests.cs` |
| 164 | `P webserver/FileTypeTests.cs` |
| 165 to 167 | `P webserver/SlowUploadTests.cs` |

plang: the five tests under `HowFarUp` in `test/plan/webserver/start.goal`.
Changed: `loop/ForeachChainTests` — a `cancel it` with no event running is now an error (row 153), so its case became
`ACancelInAnItem_WithNoEventRunning_IsRefused` (red until the code is there).

# webserver stage 5: the rows and where each is tested

The brief gives no table, so these are numbered here. All are stubs.

| # | Test | File |
|---|---|---|
| 168 | `OnlyABrowser_GetsAWholePage` | `W LayoutTests.cs` |
| 169 | `WhatIsWritten_StandsWhereMainIs_InOrder` | `W LayoutTests.cs` |
| 170 | `TheLayout_StreamsWithThePage` | `W LayoutTests.cs` |
| 171 | `ALayoutThatFails_BeforeAnythingIsSent_IsThe500Page` | `W LayoutTests.cs` |
| 172 | `ALayoutThatFails_AfterTheTopWent_EndsTheAnswer` | `W LayoutTests.cs` |
| 173 | `WhatAVariableHolds_IsText_AndMainIsNot` | `W LayoutTests.cs` |
| 174 | `ALayoutOutsideTheApp_IsRefused` | `W LayoutTests.cs` |
| 175 | `EachServer_HasItsOwnLayout` | `W LayoutTests.cs` |
| 176 | `AStatusTheGoalSet_Stays` | `W LayoutTests.cs` |
| 177 | `BeforePageLoad_RunsForAWholePageOnly_AfterBeforeRequest` | `W LayoutTests.cs` |
| 178 | `BeforePageLoad_CanEndTheRequest` | `W LayoutTests.cs` |
| 179 | `TheAppsPageFirst_ThenTheBuiltIn_ByStatusThenFamily` | `W ErrorPageTests.cs` |
| 180 | `OnlyTheAppsOwnPage_HasTheLayout` | `W ErrorPageTests.cs` |
| 181 | `AnOwnPageThatFails_GivesTheBuiltIn` | `W ErrorPageTests.cs` |
| 182 | `AnErrorsPage_SaysItsNumberAndNothingElse` | `W ErrorPageTests.cs` |
| 183 | `WhatAVisitorCouldWrite_IsText` | `W ErrorPageTests.cs` |
| 184 | `TheDevelopersPage_SaysAllOfIt` | `W ErrorPageTests.cs` |
| 185 | `ASecret_IsHiddenOnTheDevelopersPage` | `W ErrorPageTests.cs` |
| 186 | `OnlyThatRequest_IsADevelopers` | `W ErrorPageTests.cs` |
| 187 | `AProgram_GetsNoPage` | `W ErrorPageTests.cs` |
| 188 | `AfterSomethingWasSent_NoPageIsAdded` | `W ErrorPageTests.cs` |

plang: the eleven tests under `Pages` in `test/plan/webserver/start.goal`.
After the stage 8 rulings, cases added in `CancelTests`, `GuardStatusTests` and `SlowUploadTests`.
