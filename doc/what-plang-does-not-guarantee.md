# What PLang does not guarantee

For someone deciding whether to trust PLang. The question this page answers: where do the other trust pages stop?

Each point is something a reader might assume and cannot rely on today.

- **A saved key is not encrypted at rest.** The saved decider key was found in plain text in `.data/setting/data.sqlite`, in a file whose own mode is readable by any user, inside a folder (`.data/setting/`) that is `rwx------` on Linux. The operating system's file permissions on that folder are the protection; on Windows plang sets none. See [keys](keys.md).
- **A secret is masked, not locked away.** A key shows as `****`, but a goal can send it where a step names it, read the environment it came from, or print what a server answered back. See [secrets](secrets.md#what-plang-does-not-do).
- **A built step may not do what you wrote.** A build that ends `Saved` does not prove the step means what you meant. Two builds of vague steps ended `Saved` with exit 0; one then stopped at run time with a `NullReferenceException`. Read the output of a first run. See [when a step fails](when-a-step-fails.md).
- **A variable inside a model message is sent as its value.** Anything a message names leaves the machine for the model service. Read what a message names before you run an app. See [what leaves the machine](what-leaves-the-machine.md).
- **A build sends your steps to a service.** The text of each unbuilt step goes to the decider service. File contents and the app's path did not appear in the one request read. That is one request, not a promise about all of them.
- **An app's own folder is its own.** It reads, writes and runs anything there, an app inside it included. Run from a folder that holds your home folder or plang, it can change either. See [files and permissions](files-and-permissions.md).
- **A program or DLL an app ships runs as you.** plang's file rules hold for plang's own steps. That code reads what your account reads, every app's keys included, and nothing asks first.
- **An app can draw on a terminal it shares.** Text an app writes reaches the terminal as written, so it can change how what is on screen looks.
- **A permission on a URL with a `*` covers `%2F` too**, which many servers read as `/`.
- **No network proof.** The runs saw no request beyond those named on [what leaves the machine](what-leaves-the-machine.md). That is not a packet capture.
- **Windows and macOS were not run.** Every run behind these pages was on Linux. File modes and path behaviour may differ.
- **No step revokes a stored permission.** A `y` lasts one run. An `a` lasts across runs.
- **No certification or compliance claim.** Nothing here says PLang meets a standard or a law.
- **Not every statement has a test.** Where a page says a test was not found, that is a gap, not a proof of safety.

When a statement here changes because the code changed, [verify.md](verify.md) has the date-less row that says how it was checked. Re-run it.
