# Where `AssertTests` behaviours are tested once the ten go

"Added" means nothing tested it for `compare` before; it is in `CompareTests` now.

| AssertTests | Now |
|---|---|
| AnOperandThatCantBeRead_IsTheAnswer | CompareTests, same name (added) |
| AVariableSetToNull_IsNull | CompareTests, same name (added) |
| AnOperand_IsReadOnce | CompareTests, same name: holding and failing, either side (added). `CompareFailureTests.AComputedSide_IsReadOnce…` had one failing row |
| Equals_Failing_NamesTheValue_NotTheVariable | CompareFailureTests.TheFailure_ShowsWhatWasAsked_AndWhatWasMet |
| NotEquals_Failing_ShowsASensitiveValueMasked | CompareFailureTests.ASecret_IsShownMasked |
| Equals_SameInts / DifferentValues, NotEquals_Different / SameValues | CompareTests.AnAssert_AnswersAsAnIfDoes, the `==` and `!=` rows |
| Equals_IntAndDouble, Equals_Strings, Equals_NullBothSides, Equals_NullVsValue | the same test, `==` rows (added) |
| Equals_CustomMessage_IncludedInError | CompareTests.TheStepsMessage_IsTheErrorsUserMessage (added) |
| IsTrue_ True / False / NonZeroNumber / Zero / Null | CompareTests.AValueAlone_IsItsTruth (added) |
| IsFalse_ False / True / Null | the `==` rows with `false`; null in AVariableSetToNull_IsNull |
| IsTrue_ / IsFalse_ Path… (four) | CompareTests.APath_IsAskedWhetherItIsThere (added) |
| IsNull_, IsNotNull_ (four) | the `isempty` / `isnotempty` rows with null and a text (added) |
| Contains_ String / List, holds and doesn't | the `contains` rows |
| Contains_NullValue_Fails | a `contains` row with null on the left (added) |
| Contains, the two sides in either order | goes: the plan changed it, Left holds Right (a row says so, added) |
| GreaterThan_, LessThan_ (six) | the `>` and `<` rows |
