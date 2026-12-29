# Conditions

For someone writing a program. The question this page answers: how do I make a step run only when something is true?

## if

```plang
- set %n% = 3
- if %n% is 3, call Three
- if %n% is 4, call Four
```

Only `Three` runs.

Compare with `is`, `>`, `<`, `==` and the other operators of the `condition` module. See [the condition module](../os/system/modules/condition/start.md) for the full list.

```plang
- if %n% > 2, call Big
```

## and, or

```plang
- if %a% > 1 and %b% < 10, call DoThing
- if %a% == 1 or %b% == 2, call DoThing
```

(From `test/module/condition/compound`, which passes.)

## else

```plang
- if %x% > 100, call WhenBig, else call WhenSmall
```

(`test/module/condition/if/elsebranch`, passes.)

## A body of steps

Indent steps under the `if`. They run only when it holds:

```plang
- if %flag%
    - set %innerRan% = "yes"
```

(`test/module/condition/if/substepsfalse`, passes: a false `%flag%` skips them.)

## Empty and null

`is empty` is true for an empty text, an empty list, an empty dict, a variable or field that is there with nothing in it, a table with no rows (also a `.csv` with only its header line), a folder with nothing in it and a file of 0 bytes. It is not true of `0` or `false`, so `if %quantity% is empty` doesn't catch a typed 0, while `if %quantity%` alone is false for it. `is null` is the same question as `is empty`.

`equals` compares what a value is: two paths are equal when they name the same place, two images when they have the same bytes, two texts whatever their capitals. `contains` on a path or an id asks its letters.

A variable that was never set, or a field the value does not have, is not empty: the step stops with `VariableNotFound`. To ask whether it is there, write `if %x% is set`. `if %x% exists` asks whether the thing is there: for a path, a file, a folder or a url, on the disk or the server. See [variables](variables.md#a-field-that-is-not-there) and `test/module/condition/if/MissingIsEmpty.test.goal`.

## Return from an if

```plang
Early
- if %done% is true, return "early"
- return "late"
```

The `return` is inside the `if`. With `done=true` the goal answers `early`, with `done=false` it answers `late`. A run of this goal in a scratch app printed `early`.
