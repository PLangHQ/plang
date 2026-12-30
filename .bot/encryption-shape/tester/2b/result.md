# tester — encryption 2b: an app made on runtime2, run with 13d8322db

Old: runtime2 bd90c71a3. New: 13d8322db. One app in formal steps (saved `.plang` file, saved llm setting, an "always"
permission on a file outside the app), its own throwaway HOME. The old-built `.pr` files run unrebuilt.

## New binary on the old folder
- reading the file: `SignatureInvalid (400): Signature verification failed`. Says nothing about what to do.
- `%!identity%`: exit 0, prints `{"name":"identity"}`, the same as before. No error.
- signing, and reading outside the app: `SettingSignatureInvalid (403)`, which says to move the app's
  `.data/setting/data.sqlite` aside.
- the saved setting: `SettingsUnreadable (400)`, "Set it again".
- all three stores and the file are byte for byte unchanged.

## After moving the app's store aside
- sign works, with a new identity. The setting is its default (the saved value is gone, no error).
- the file is still `SignatureInvalid`, until it is made again.
- reading outside the app still stops with `SettingSignatureInvalid`, naming a second store:
  `~/.local/share/plang/.data/root/.data/setting/data.sqlite`.
- with that one moved too: the permission is asked again, then holds, and everything goes on.
