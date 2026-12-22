# tester v18 — identity at bfedd22e3: PASS

## Runs
`env -u OPENAI_API_KEY ./dev.sh full` (Gate build, PlangConsole included):

| Modules | Types | Wire | Data | Generator | Runtime | plang --test |
|---|---|---|---|---|---|---|
| 1736, 1 red (the known one) | 1091 | 688 | 934 | 195 | 1457 | 332: 331 pass, 1 skipped |

No new red names. The sqlite crash did not show.

## The six from v17: closed
Read the pins: `APermission_LetsOnlyItsVerbs`, `APermission_IsOnlyForItsApp`, `APermission_CoversOnlyItsPath` (held, glob, exact), `AGlobPermission_ReachesIntoFolders_OnlyWithTwoStars`, `APermissionNamingNoVerb_IsToRead`, and the `named` pin in the terminal `PermissionTests`. Not re-mutated: codeanalyzer v97 saw 1-5 red, the coder 6.

## From the outside (probes: `TesterProbeTests.cs.txt`, output `probe.log`)
- Misleading URLs are shown as the address the request goes to; control characters and RLO are percent-encoded. `evil.com\@trusted.com`, `trusted.com%40evil.com`, `*.a.com` are no URL.
- A file or URL path with a wildcard asks nobody and says why. A `*` in a URL's query is asked for as written.
- "a" holds on the next run (new root and sub app, same folders) for a file and a URL, also typed another way; another file, query, scheme or verb is refused.
- An app in `/` reads the drive; the root's key is refused by name, by `.DATA.` and through a link.
- An app whose `.data` is a link is refused everything outside its folder, nobody is asked, nothing lands in the link's target.
- An IPv6 scope takes words into the question: `https://[2001:db8::1%25trusted.com]/x` is shown as typed (the brief's question for security; I did not run whether a connect looks it up).

## Findings
1. (ran, major; for security) A **file** path reaches the question raw. `PermissionDenied`'s path and the `ask user` output carry ESC, CR and U+202E as they are: `.../secret<ESC>[2K<CR>ok` erases the line the person was reading and writes its own. The grant is still for the real, odd name, but an app asking to `write` a new file in a folder that acts on files (an autostart folder) can make the question name another place. `os/system/permission/HandlePermissionDenied.goal` writes `%path%` straight out; the value is `PermissionDenied.Path` from `module/permission/code/Default.cs` (`place.Relative(context)`). Likely older than the branch (not run on runtime2). URLs are safe.

## Pins that would stay green if access were wider
None found by reading the new tests against the diff. Only the codeanalyzer's known one: `shortcut/list`'s `IsTop` return can't be pinned without writing to `/`.

No coverage run.
