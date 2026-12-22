# v98 — c5ce49a24 (198) and aaeddfb47 (an identity in text is its key)

Verdict: **FAIL (coder), small.** One gap in `path.Unasked`: it names categories, not what a person can't see, and misses characters that render blank. Everything else holds.

## Finding 1 — `Unasked` misses characters that are not seen (decision 198's own claim)
`path/this.cs` `Unasked` stops at Control, Format, LineSeparator, ParagraphSeparator and a half surrogate. Characters that render blank, or attach invisibly, but are in other categories (Unicode database):
- **Lo:** U+3164 HANGUL FILLER, U+FFA0 HALFWIDTH HANGUL FILLER, U+115F and U+1160 (choseong/jungseong fillers);
- **So:** U+2800 BRAILLE PATTERN BLANK;
- **Mn:** U+034F COMBINING GRAPHEME JOINER, U+FE00–FE0F variation selectors;
- **Zs:** U+00A0, U+2000–200A, U+3000: shown as a space where the person reads a plain one;
- **Co:** private use.
A person asked about `report⠀.txt` or `report\u3164.txt` reads `report.txt`, the same way as with `\u200b`, which the commit does close. I checked the categories against the Unicode database; I did not run the characters through `Unasked`. Fix class: one of (a) the default-ignorable set plus the Zs other than U+0020, Co and unassigned; (b) show the person the path with every character that is not a printable ASCII or a letter/digit/punctuation escaped (`\u3164`), and keep the denial for control and unpaired surrogates. Lookalike letters (Cyrillic `а` for `a`) are not unseen and no list covers them; a URL's host is punycode, a file name is not. That is a known limit, not part of this finding.

## Mutations (my own worktree, each reverted, trees clean)
- `Unasked`: the four categories and the half surrogate, taken out together (each arg depends on one category): all 10 `ANameWithUnseenCharacters…` / `ANameWithHalfASurrogatePair…` red (control ×3, format ×3 incl. U+202E and the tag character, line and paragraph separators, both surrogate halves).
- `Unasked`: the wildcard line taken out: the 3 `APathWithAWildcard_AsksNobody_AndSaysWhy` red.
- The IPv6 scope check taken out: the 3 `AnIPv6AddressWithAScope_IsNoUrl` red.
- `Redirect_ToAnIPv6AddressWithAScope_IsJudgedWithoutIt` stays green with the scope check and the `Host` form both taken out: the scope never reaches the address because `Uri.ToString()` at `http/this.cs:449` writes it without one. The pin guards that line (red with `OriginalString`), not this commit's; the commit message says otherwise (small).
- `Host` against `$"[{IdnHost}]"` for a valid IPv6: equivalent (no pin differs).
- aaeddfb47: the `Write(text.Writer)` override taken out: `AnIdentity_InText_IsItsPublicKey…` and `TheQuestion_NamesTheAppByItsKey_NeverByTheNameItChose` red. The three text paths one at a time (earlier asserts dropped in my copy of the test): the interpolation `"I am %MyIdentity%."`, the plain-text channel (`Expected … key`), and the list (`["key"]`) each red on its own.

## Who reads an identity's old JSON out of a text: nobody I found
`Identity.Create` reads a text as a public key (`identity.cs:165`), so a key written in text round-trips through `give`, `is %MyIdentity%` and `Compare`. The goals that name an identity (`HandlePermissionDenied.goal`, the identity tests) pass the value or compare it with `is`; none parses text. No header or prompt in `PLang/app` writes an identity as text (no `X-Plang`/identity header in the C#; the permission question is the one prompt, and it now shows the key). Fluid's system variables answer as the value does. Before this commit the text of `%identity%` was JSON that `Create` could not read back as a key, so the change repairs a round trip.

## Not run
No bench (neither commit is on a path the bench measures, as you said).

## Correction (after the architect's ruling)
Finding 1 is withdrawn. A name with a blank character is a sibling the app named itself, so a yes still covers that one place, and the app could ask for a visible sibling as well; a deny-list would also stop ordinary names (U+202F in a Mac's screenshot names, U+FE0F in emoji). No case was found where a yes gives more than the person read. What `Unasked` stops is a character that changes how the text around it shows; the comment should say that, not "isn't seen". The verdict for both commits is **PASS**; the redirect pin stays.
