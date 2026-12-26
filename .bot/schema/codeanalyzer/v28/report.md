# v28: stage 5's last round, at e1eff7661. PASS

No blocking finding. Stage 5 can go to security.

## Behaviour, the tip beside 70999e672

- **Kinds (79b1c3747):** for every type of the app, and every type made of its class with no app, with each format name
  its class declares and one it doesn't: name, MIME, extensions, text and compressible answer the same. Same object on a
  second ask. Every field `Unasked` needs is set before anyone can ask; `_kind` is read nowhere else.
- **A sub app:** an operator's text, a path's name, a `list<duration<iso>>`, a choice list set in the sub app: as in its
  maker.
- **The catch (5390a365d):** 23 types × 5 bad values (200 deep, a bad url, a NUL, empty, a word) answer the same keys.
- **The only difference seen:** an iso list, refused at 70999e672 (v25), works.
- **Red tests:** the C# Modules suite's 54-55 are the same names at both, but for flakes (`S812` with no file, red on both
  run alone; `S613`). The one red plang test, `EachRowIsAnOrder`, fails the same way at 70999e672. The other suites are
  green.
- 277537b69: probed in v27's notes.

## Bench

A B A B in one sitting, load under 3 (the first row of each pair of sittings waited out at more). Rows in
`Tools/Bench/record.md`.

| | branch start (fab9cf265) | before the lazy kind (97dafa25d) | tip (e1eff7661) |
|---|---|---|---|
| sub app birth | 53 KB, 0.17 ms | 53 KB, 0.26-0.34 ms | **41 KB**, 0.11-0.16 ms |
| root birth | 2205 KB, 14.3 ms | 2257 KB, 18.7-19.5 ms | **2124 KB**, 13.4-16.8 ms |
| sub request app | 242 KB, 1.1 ms | 245 KB, 1.2 ms | **209 KB**, 1.0-1.3 ms |
| root request app | 4045 KB, 27-30 ms | 4081 KB, 27-31 ms | **3610 KB**, 24-25 ms |

- Held memory is flat (2.0-2.1 MB at 3,000 requests). No number is worse than the branch's start beyond noise.
- "Before the lazy kind" to tip is 79b1c3747 and a1ef50b7c together.
- `plang --test` 4.5 s (376 pass, 1 fail).

## Small, for the next commit in these files

- `path/http/this.cs` `Extension` repeats the line of `path`'s private `Text(part)`.
- `type/this.cs`: `_format` holds a kind's name, while `kind.empty._format` beside it is a kind.

`Written` stays on the base: taken. The `value`/`whole` naming is mended (a1ef50b7c).

## Older, noted in v27's notes

`list.add` puts a `text` into a choice list (`"nope"` is taken); a kept choice list reads back typed `list<choice>`.

## Verdict: PASS, to security
