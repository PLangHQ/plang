# encryption: docs

**Version:** v1, the docs of stage 5.

## What this is
plang encrypts a value for the app, a friend or a password, and tells who signed a value apart from who sent it. The docs say what a developer sees and where it doesn't protect.

## What was done
See `v1/result.md`. Not done, and plang-builder's: the teaching under `os/system/modules/` (its signing examples and notes still say `contracts`) and the type pages. Not merged: a fault in saving a signed plain number is being traced, and the llm tests run live last. The page says nothing of that fault.

## Code example
```plang
- encrypt %order%, write to %secret%
- save %secret% to 'order.plang'
- read 'order.plang', write to %back%     / open, and %back!encryption% says it came encrypted
```
