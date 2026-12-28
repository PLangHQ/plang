# loop-once — codeanalyzer v1: NEEDS WORK

824ea3bc3 against runtime2 45bf5ca48. One finding. The design is right and the rest holds.

## Finding: a chain that wasn't read from a `.pr` runs its loop wrong (pattern: a birth fact, set at every birth)

A loop now knows what it runs only from `Attach()`, and only the two `.pr` readers call it. A chain born from formal and
given to a step (`formal/reader.cs:52,261,295`, then `step.Set("code", …)` at `goal/step/this.Item.cs:43-51`) is never
attached: `Body` is null, so the loop runs nothing per item and the chain runs the actions once, after it.

Probed: a step's code written by `step.Set` from a formal read, then `goal.Start`:

| `loop.foreach([1, 2], %i%); list.add(%log%, %i%)`, `%i%` is 9 before | `%log%` |
|---|---|
| parent | `1,2` |
| branch | `9` |

That is the bug this branch fixes, with no error. The path is narrow: a program that writes a step's code and runs it
before the goal is read again (`set %step.code% = …`). The builder writes and saves; I found nothing of its own that runs
the written object.

**Fix, tried:** attach where the formal reader finishes a chain, so a chain is whole at birth as a read one is:
`list.Attach()` after line 53, `actions.Attach()` after line 262, `child.Code.Attach()` after line 295. Then the loop
gives `1,2`, in an `if`'s body too; `LoopOnceTests`, `RecoveryClauseTests`, `CancelledChainTests`, `ForeachChainTests`
and `FormalReaderTests` are green. It also makes a written chain's clauses take effect: today
`…; on.error(…)` written that way ends in `DivideByZero` (the parent ignored written clauses too).
(Attaching in `step.Set` instead misses the `if`'s body, and would bind an already read action's clause twice.)
It wants a test: a loop in a written step.

## The four points

1. **`actions.Attach()` in the recovery reader.** I found no double attach. Each read makes its own actions, `Recovery`
   is the one `list<action>` slot, and a recovery inside a recovery attaches its own level once. With the line out,
   `RecoveryClauseTests` and the loop-in-a-recovery tests go red.
2. **`write to` after a cancel.** It holds for any action, and only for what `Belongs` to the one just ended (its
   clauses and its keeps). Nit: `list/this.cs:49` carries `before = action`, where `Attach`, `Build` and the chain check
   carry `action.Anchor(before)`. No chain I could build tells them apart; the anchor would read the same everywhere.
3. **Cost** (Release, TieredPGO=0):

   | | parent | branch |
   |---|---|---|
   | run 1 step; 10 steps; 10 actions in one step | 6,952; 58,576; 47,419 B | the same |
   | read the same three | 11,800; 81,776; 62,579 B | the same |
   | run a loop of 10 items; with a keep | 86,552; 91,968 B | 86,184; 90,776 B |
   | read a step with a loop; with a keep | 17,536; 25,752 B | 18,104; 26,416 B |

   A step and an action pay nothing. A loop pays ~600 B once, at read, and gives back ~37–120 B an item.
4. **Nesting.** A loop in a loop, in an `if`'s body and in a recovery are covered by the tests; a loop in an `if` inside a
   loop logs `7,8,7,8` as on the parent. In parallel, probed with a file per item: the items run, what follows the loop
   runs only for items, and an inner recovery recovers its own item.

## Tests (mutations, reverted)
| taken out | red |
|---|---|
| `Belongs` exemption from the cancel | `CancelledChainTests` 1, `ForeachChainTests` 1 |
| the recovery reader's `Attach` | `LoopOnceTests` 3+, `RecoveryClauseTests` 2 |
| a keep with an item's action after it staying the item's (`list/this.cs:232`) | `ForeachChainTests` 1 |

## Shape
`Body` is one member on the element, overridden by the loop; `foreach` no longer searches its step or marks its answer,
and `Start(from, to)` and `After` are gone. No locked surface gets a member. `foreach.cs:6`'s summary still says it runs
"the remaining actions in the step"; it is the remaining actions of its chain.

Not run: `./dev.sh full`, the plang tests.
