# security: what to re-run when stage 2 of `sensitive` is built

The tables in `result.md` (../), `sign-ruling.md` and `leak.md`, again, plus:

- **Sinks not reached yet:** a callback, a tool's arguments, a snapshot, a template file, an llm message.
- **Pinned items:** a stored secret into each sink; a signed message relayed byte for byte; views compared by identity;
  `verify` refuses the mask's digests; a built text is a secret; `sign` stops, properties included.
- **Ruling 45 (replaces 43), each stops for a secret, named or inside something bigger:**
  1. `window.post` and `window.call`
  2. `archive.pack` of a value
  3. sub app → parent, the call's arguments
  4. parent → sub app, the call's arguments (`%container.goal[…]%`)
  5. sub app → parent, the reply
  6. parent → sub app, the reply
- **Ruling 77, redirects** (`redirect.md`), for `request`, `download`, `upload`, llm calls and the url path's client:
  - A → B drops the secret header, a content header too (`Content-Disposition` sits on the content, not the request);
    A → B → A doesn't get it back; A → A → B is judged against A.
  - A body with a secret sent again stops, by what that client really sends: the path client keeps a POST body on
    301 and 302, .NET's doesn't.
  - http → https followed, default ports only; subdomain is another origin; https → http still not followed.
  - `!Url` and the error show no secret from a `Location`.
- **Rulings 91 to 93** (only these are asked again):
  - 91: every door that writes a setting (whole, one member, a dict of options, `list.add` / a dict change on it);
    an unread value (`%m%`) is read to be judged; what is stored is what was judged, one read.
  - 92: a `.plang` file that doesn't parse, or has more after its first value, isn't pasted; `"got %m%"`, `as text`
    after the read, `base64` and a prompt with `%m%` don't carry the characters; read `as text` / `as binary` does.
  - 93: an llm message's `role` and `images`, plang's error.
