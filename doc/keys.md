# Keys

For someone deciding whether to trust PLang. The question this page answers: where do my keys live, and who can see them?

PLang uses two keys of the service kind: the **decider key** for the build (`TYPESAFE_API_KEY` or `%!llm.decider.setting.key%`) and the **model key** for steps that ask a model at run time (`OPENAI_API_KEY` or `%!llm.setting.key%`). See [install](install.md#the-key-a-build-needs).

## Where they come from

A key is read from the app's saved setting, else from the environment variable. With none held, a build asks once for the decider key, and a run that needs the model asks for the model key (`MissingLlmKey (401)` when no one answers). The answer is saved in the app.

## Where a saved key is kept

In the app's settings store, `.data/setting/data.sqlite`, under the app's folder.

- A search of that file for the saved decider key found it, in plain text. It is not encrypted there. (Checked by searching the file for the key from the file it came from, without displaying either.)
- The file's mode on Linux was `rw-r--r--`, but the folder it is in, `.data/setting/`, is `rwx------`: opening the store sets it (`PLang/app/store/sqlite/this.cs:109-114`), and a folder made by an earlier version is set the next time the app opens. Another user of the machine cannot reach the file through that folder. `.data/` itself stayed `rwxr-xr-x`. The file's own mode is not what protects it. Run: an old app folder (`.data` 755, `.data/setting` 755, `data.sqlite` 644) opened with this build ended with `.data/setting` at 700 and the rest unchanged. On Windows nothing is set, and a mode is lost when the folder is copied through git or a zip.
- A step's file actions are refused in `.data/`, whoever runs them (see [files and permissions](files-and-permissions.md)). The operating system's file permissions are what stop another user of the machine. A program or DLL an app ships runs as you, so it reads the file.

An identity is kept as a setting, so its private key is in the same store, unencrypted.

## What is printed

The model key and the decider key are [secrets](secrets.md): `write out %!llm.setting.key%` prints `****`, and so do debug output and errors. The setting written whole leaves the key out.

That is what plang shows. It is not a wall around the characters: a goal can read the environment a key came from, and a server that answers back what it was sent returns plain text. See [what plang does not do](secrets.md#what-plang-does-not-do). Read an app's goals before you run it.

## What is sent with a key

plang sends a key in an `Authorization: Bearer …` header to the service it belongs to. A step of a program that names the key sends it where the step says, so look for steps that name `%!llm.setting.key%`. See [what leaves the machine](what-leaves-the-machine.md).

## Tests

That a key is shown as `****` and sent whole is covered by C# tests (`PLang.Tests/Modules/App/Modules/sensitive/SensitiveKeyTests.cs`). That a saved key is stored as plain text comes from a run.
