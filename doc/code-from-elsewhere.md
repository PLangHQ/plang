# Code from elsewhere

For someone deciding whether to run an app or a goal they did not write. The question this page answers: what can it do to me, and what stops it?

## Running an app means trusting its code

The permission question ([files and permissions](files-and-permissions.md)) keeps an app's own steps inside its folder. It does not hold the code an app brings: a program or DLL in its folder runs as your user, with no question, and reads what you can read, every app's keys included.

Before you run an app you did not write, look in its folder:

- programs and DLLs, and the steps that run or load them;
- its `.goal` files: a path that starts with `//` (outside the folder), a step that calls an address or asks a model (it sends data out), a step that writes a key variable with `write out`;
- `system/permission/HandlePermissionDenied.goal` and `system/event/PermissionDenied.goal`, its own versions of how permission is asked and given. The first decides who gets into its folder.

This list is what to look at first, not all a goal can do. Do not run `.pr` files without the `.goal` beside them: a `.pr` is what the builder wrote, and it is not meant to be read by hand.

Run it from a folder of its own, never one that holds your home folder or plang.

## A sub app

An app can make a sub app (`run app`). A sub app:

- is made in its maker's folder or under it, never in a `.data` folder: a breach answers `OutsideItsMaker` (400) at birth;
- on a folder of its own has its own identity and its own permissions;
- needs a permission for anything outside its folder, its maker's folder included;
- reads its maker's types, modules and goals through layers and never writes them. What it adds goes to its own layer.

Its maker can act through it: it may write into the sub app's folder and start it.

## What a goal cannot do on its own

With no permission and nobody to answer, a step is refused any path outside its app's folder. A step is refused every `.data`. It cannot export a private key.

## What was not tried

- Loading and running a goal from another author's folder as a stranger.
- A network goal or an `http` step inside a sub app.
