# tester — identity

**Version:** v18 (bfedd22e3). **Verdict:** PASS.

**What this is:** the identity branch gives each app its own key, and access to a path is something the app the path is in signs.

**What was done:** full gate matched the brief; v17's six missing pins are in; black-box probes of the permission question, "always" across runs, an app in `/` and a linked `.data` (`v18/`). One finding for security (`v18/result.md`): a file path's control characters reach the question raw. Next: security.

**Example:** a file named `secret<ESC>[2K<CR>ok` is shown to the person as written, erasing the line before it.
