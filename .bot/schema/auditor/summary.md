# auditor: schema

## Version
v2 (the last word), at a93207460 against runtime2 a9fe0e380.

## What this is
`schema`: a json schema file, or fields written in the step, is a plang type. Data made of it is checked then and at
every later write, keeps the type, and is sent as plain data.

## What was done
- **v1: FAIL** on two things to settle (core additions with no yes, no docs list). No wrong behaviour.
- **v2: FAIL on one docs line**, by reading only. All v1 findings are settled.
  `Documentation/v0.2/schema.md:154` says data from somebody else never says its own type; an `application/plang`
  answer to a signed request does (backlog, `from-outside`). No code change.

What is left: the docs bot rewords that line, then the branch can merge. No new audit unless code changes.

## Code example
`PLang/app/module/http/code/Default.cs:492`: only an unsigned request is refused a plang answer.

```csharp
return unsigned && IsPlang(format) ? new("Unsigned request received a plang response — this is not allowed", "UnsignedPlang", 403) : null;
```

## After review
v1's answers: decisions 243 and 245 (Ingi's yes to the five additions), `plan/docs.md`, backlog "From the audit of
schema", 9abfbebed.
