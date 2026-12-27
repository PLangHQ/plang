using System.Runtime.InteropServices;
using Verb = app.type.item.path.verb;
using FilePath = app.type.item.path.file.@this;
using PathItem = app.type.item.path.@this;
using Disk = app.type.item.path.file.filesystem.@this;
using Place = app.type.item.path.file.place.@this;

namespace app.module.terminal.code;

/// <summary>
/// The terminal's way of holding a program to the folders the step gives it (<c>terminal.start(…, Read=[…], Write=[…],
/// Delete=[…])</c>), enforced by the kernel (Linux Landlock): the program touches those folders, with their verbs,
/// and nothing else — not even what plang itself may. A fresh thread locks itself to them and starts the program
/// there: a process is born with the lock of the thread that started it, and keeps it through exec, so the program
/// can never lift it, while the rest of plang never was locked. The thread ends with the start.
///
/// <para>Each verb on a folder first passes the folder's gate: a program is never given more than the app may touch
/// itself. The kernel holds folders, named exactly: a glob is refused. A verb is its rights, and only its own: read — read files, list folders; write — write, make,
/// move and link (a checkout makes symlinks; <c>git mv</c> moves between folders); delete — remove (a program that
/// replaces files, as git does its locks, needs write and delete). Execute is not given to a
/// program yet. Besides its permissions a program reads its own file and the system's libraries (/usr /lib /lib64
/// /bin /sbin /etc /sys /dev — not /proc, where it would read plang's own environment) and writes /dev/null. No /tmp:
/// a program that writes temporary files needs a permission for a folder (and to be told of it, e.g. TMPDIR). It starts
/// with none of plang's environment (<see cref="Environment"/>): what it needs, the step gives it.</para>
///
/// <para>Fails closed: where the lock can't be made (not Linux, no Landlock 3, a folder that can't be held), the
/// program isn't started. Not held yet: the program runs as plang's own user, so it can signal plang (Landlock's
/// scoping of signals comes with Linux 6.12; WSL has 6.6), and it reaches the network freely — network permissions
/// are to come.</para>
/// </summary>
internal sealed class Sandbox
{
    /// <summary>Read (and run) only: what a program needs to start — its libraries and the system's own
    /// settings. Not /proc: there it would read plang's own environment.</summary>
    private static readonly string[] Base = ["/usr", "/lib", "/lib64", "/bin", "/sbin", "/etc", "/sys", "/dev"];
    /// <summary>Written by most programs, holding nothing: the one system path a program may write.</summary>
    private const string Sink = "/dev/null";

    /// <summary>What a held program's environment starts with — none of plang's own (its keys are there): where programs
    /// are, and text as UTF-8. The settings and the step add what the program needs.</summary>
    internal static readonly IReadOnlyDictionary<string, string> Environment = new Dictionary<string, string>
    {
        ["PATH"] = "/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin",
        ["LANG"] = "C.UTF-8",
    };

    /// <summary>A folder (or file) the step names, and the verbs it gives the program there.</summary>
    internal sealed class Rule(PathItem path)
    {
        public PathItem Path { get; } = path;
        public HashSet<Verb> Verbs { get; } = [];
        /// <summary>The place its gate judged, what the program is held to.</summary>
        public Place? Place { get; set; }
        /// <summary>The kernel rights its verbs give, each verb only its own.</summary>
        public ulong Rights => Verbs.Aggregate(0UL, (rights, verb) => rights | Landlock.Rights(verb));
    }

    private readonly global::app.module.terminal.type.program.IProgram _asked;
    private actor.context.@this _context => _asked.Context;
    // each folder named, once, whatever verbs name it
    private readonly Dictionary<string, Rule> _rules = new();

    /// <summary>The program file it holds, read and run, nothing else of its folder: known once it is found
    /// (<see cref="Hold"/>).</summary>
    private Place? _program;

    /// <summary>The hold the step <paramref name="asked"/> names: its folders for each verb (<c>Read</c>, <c>Write</c>,
    /// <c>Delete</c>), read when it holds the program.</summary>
    internal Sandbox(global::app.module.terminal.type.program.IProgram asked)
    {
        _asked = asked;
        Held = Named(asked.Read) || Named(asked.Write) || Named(asked.Delete);
    }

    // a list the step names, as written before it is read (a %ref% names folders even when it holds none); one left out
    // is its fallback, nothing
    private static bool Named(data.@this? paths) => paths?.Peek() is { } item and not global::app.type.item.@null.@this;

    /// <summary>Whether the step names any folder list — even an empty one: then the program is held, never free.</summary>
    internal bool Held { get; }

    // Takes the folders the step gives the program for verb: each named exactly, the place itself. A list left out takes
    // nothing; one named but holding none, a folder that is no path, a glob or a place reached through a link is refused
    // (PermissionInvalid) — a step that fences a program never runs it free.
    private async Task<data.@this> Take(Verb verb, data.@this<global::app.type.item.list.@this<PathItem>>? paths)
    {
        if (!Named(paths)) return _context.Ok();
        var named = paths!.Peek();
        var given = await paths.Value();
        if (!paths.Success || paths.Error != null) return paths.Error != null ? _context.Error(paths.Error) : paths;
        if (given == null)
            return Invalid($"The step gives the program {verb} on {named}, which holds none — name no folders to run it free.");
        foreach (var row in given.Rows(_context))
        {
            // a folder read as empty names nothing to hold (an empty path would be the app's root)
            if (await row.Value<PathItem>() is not { } path || string.IsNullOrEmpty(path.Absolute))
                return row.Error != null ? _context.Error(row.Error) : Invalid($"{row.Name} is no path to {verb}");
            if (path.Glob != null)
                return Invalid($"{path.Absolute} is a glob: the kernel holds a program to folders, named exactly");
            // the place itself, never a link to elsewhere: a folder given through a link would hold the program to
            // where it leads, which no one granted
            // (//tmp/x, an os-absolute path as plang keeps it, is /tmp/x on the disk; the disk is asked on Linux, the
            // only place a program is held)
            if (OperatingSystem.IsLinux() && path.Location(_context.Filesystem)?.Absolute is { } real
                && real.TrimEnd('/') != System.Text.RegularExpressions.Regex.Replace(path.Absolute, "/{2,}", "/").TrimEnd('/'))
                return Invalid($"{path.Absolute} is reached through a link (it is {real}): name the place itself");
            if (!_rules.TryGetValue(path.Absolute, out var rule)) _rules[path.Absolute] = rule = new Rule(path);
            rule.Verbs.Add(verb);
        }
        return _context.Ok();
    }

    /// <summary>Holds <paramref name="program"/> to the folders the step names: null when each is good, the kernel can hold
    /// it, and each verb on each folder is one its gate lets the caller use; else why not, or the gate's question that
    /// waits for its answer, for the caller to hand back. A folder that is no good is
    /// refused first, whatever the kernel can do; a kernel that can't hold a program refuses before any folder is put to
    /// its gate, so no one is asked for a program that can't be held.</summary>
    internal async Task<data.@this?> Hold(Place program)
    {
        // each verb's list, its own
        if (await Take(Verb.read, _asked.Read) is { Success: false } read) return read;
        if (await Take(Verb.write, _asked.Write) is { Success: false } write) return write;
        if (await Take(Verb.delete, _asked.Delete) is { Success: false } delete) return delete;
        if (Unavailable() is { } why) return _context.Error(new global::app.error.ActionError(why, "PermissionNotEnforced", 501));
        foreach (var rule in _rules.Values)
            foreach (var verb in rule.Verbs)
            {
                var answer = await rule.Path.Authorize(verb, _context);
                if (!answer.Success || answer.Exits) return answer;
                if (answer.Peek() is not Place place) return Invalid($"{rule.Path} is no folder on this machine");
                // its verbs are asked one by one: each is an answer for the one place the program is held to
                if (rule.Place is { } held && held.Absolute != place.Absolute) return _context.Error(place.Moved);
                rule.Place = place;
            }
        _program = program;
        return null;
    }

    private data.@this Invalid(string message) => _context.Error(new global::app.error.ActionError(message, "PermissionInvalid", 400));

    /// <summary>Why a program can't be held here, or null when it can.</summary>
    public static string? Unavailable()
    {
        if (!OperatingSystem.IsLinux()) return "A program's permissions are held on Linux only.";
        var abi = Landlock.Version();
        return abi < 3 ? $"This kernel can't hold a program to its permissions (Landlock {(abi < 0 ? "is off" : $"version {abi}, needs 3")})." : null;
    }

    /// <summary>Starts the program held to its permissions — <paramref name="start"/> runs on a thread locked to them, so
    /// what it starts (by .NET, or spawned) is born locked. Throws when the lock can't be made: it never runs unlocked.</summary>
    public child.@this Start(Func<child.@this> start)
    {
        // what the thread started, or why it couldn't — set once, by the thread
        var started = new TaskCompletionSource<child.@this>();
        var thread = new Thread(() =>
        {
            try
            {
                Landlock.Restrict(Base, Sink, _program!, _rules.Values, _context.Filesystem);
                started.SetResult(start());
            }
            catch (Exception ex) { started.SetException(ex); }
        }) { IsBackground = true, Name = "permission" };
        thread.Start();
        thread.Join();
        return started.Task.GetAwaiter().GetResult();
    }

    /// <summary>The Landlock calls (x86_64/arm64 numbers are the same: 444–446).</summary>
    private static class Landlock
    {
        [DllImport("libc", SetLastError = true)] private static extern long syscall(long number, IntPtr attr, nuint size, uint flags);
        [DllImport("libc", SetLastError = true)] private static extern long syscall(long number, ref ulong attr, nuint size, uint flags);
        [DllImport("libc", SetLastError = true)] private static extern long syscall(long number, int ruleset, int type, ref PathBeneath rule, uint flags);
        [DllImport("libc", SetLastError = true)] private static extern long syscall(long number, int ruleset, uint flags);
        [DllImport("libc", SetLastError = true)] private static extern int prctl(int option, ulong a, ulong b, ulong c, ulong d);
        [DllImport("libc", SetLastError = true)] private static extern int open(string path, int flags);
        [DllImport("libc")] private static extern int close(int fd);

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct PathBeneath { public ulong Allowed; public int Folder; }

        private const long Create = 444, Add = 445, RestrictSelf = 446;
        private const int PathBeneathRule = 1, NoNewPrivileges = 38, OPath = 0x200000, OCloseOnExec = 0x80000;

        private const ulong Execute = 1, WriteFile = 2, ReadFile = 4, ReadDir = 8, RemoveDir = 16, RemoveFile = 32,
            MakeChar = 64, MakeDir = 128, MakeReg = 256, MakeSock = 512, MakeFifo = 1024, MakeBlock = 2048,
            MakeSym = 4096, Refer = 8192, Truncate = 16384;
        private const ulong Reading = ReadFile | ReadDir;
        private const ulong Removing = RemoveFile | RemoveDir;
        // write: write, make files and folders, truncate — never remove (that is delete's), and
        // + make symlink: a checkout of a repo that holds a link makes one (git, tar). Safe: the kernel checks the path a
        //   link leads to when it is opened, so a link can't lead out of what the program holds
        // + refer: a move or link from one folder to another (git mv d1/y d2/y; without it EXDEV, "Invalid cross-device
        //   link"). Safe: the kernel moves a file only where the program holds at least the same rights
        private const ulong Writing = WriteFile | MakeDir | MakeReg | Truncate | MakeSym | Refer;
        // every right Landlock 3 guards — what no rule names is refused
        private const ulong Guarded = Execute | Reading | Writing | Removing | MakeChar | MakeSock | MakeFifo | MakeBlock;
        // what a file (not a folder) can be given: execute, write, read, truncate
        private const ulong FileRights = Execute | WriteFile | ReadFile | Truncate;

        /// <summary>The rights a verb gives.</summary>
        public static ulong Rights(Verb verb) => verb switch
        {
            Verb.read => Reading,
            Verb.write => Writing,
            Verb.delete => Removing,
            _ => 0,
        };

        public static int Version() => (int)syscall(Create, IntPtr.Zero, 0, 1);

        /// <summary>Locks the calling thread: <paramref name="system"/> read and run where this system has it,
        /// <paramref name="sink"/> written, the program file read and run, each rule's path its rights — a rule's path
        /// that can't be held fails the lock, and so does one that is no longer the place its gate judged.</summary>
        public static void Restrict(IEnumerable<string> system, string sink, Place program, IEnumerable<Rule> rules, Disk filesystem)
        {
            ulong guarded = Guarded;
            var ruleset = (int)syscall(Create, ref guarded, sizeof(ulong), 0);
            if (ruleset < 0) throw new InvalidOperationException($"Landlock refused a ruleset (errno {Marshal.GetLastPInvokeError()})");
            try
            {
                // the system's folders are plang's to name: followed (/lib is usr/lib on Debian); the program's and a
                // permission's are the places the gate judged, and are held as those
                foreach (var path in system) Allow(ruleset, path, Reading | Execute, filesystem);
                Allow(ruleset, sink, ReadFile | WriteFile, filesystem);
                Allow(ruleset, program.Absolute, ReadFile | Execute, filesystem, program);
                foreach (var rule in rules) Allow(ruleset, rule.Place!.Absolute, rule.Rights, filesystem, rule.Place);
                if (prctl(NoNewPrivileges, 1, 0, 0, 0) != 0) throw new InvalidOperationException("no_new_privs was refused");
                if (syscall(RestrictSelf, ruleset, 0) < 0) throw new InvalidOperationException($"Landlock refused the lock (errno {Marshal.GetLastPInvokeError()})");
            }
            finally { close(ruleset); }
        }

        private const int NoSuchFile = 2, Invalid = 22, ONoFollow = 0x20000;

        // Gives access under path: a folder of the system's when no place is given, else the place the gate judged
        private static void Allow(int ruleset, string path, ulong access, Disk filesystem, Place? place = null)
        {
            // not followed: a link swapped in after the permission was checked is held as the link, not where it leads
            var at = open(path, OPath | OCloseOnExec | (place == null ? 0 : ONoFollow));
            if (at < 0)
            {
                var errno = Marshal.GetLastPInvokeError();
                if (place == null && errno == NoSuchFile) return;   // a system folder this system doesn't have
                throw new InvalidOperationException($"Can't open {path} for the lock (errno {errno})");
            }
            try
            {
                // what is held is what was opened: a folder above it that is a link now leads elsewhere, and the OS says
                // where
                if (place != null) filesystem.Look(place, at);
                var rule = new PathBeneath { Allowed = access, Folder = at };
                if (syscall(Add, ruleset, PathBeneathRule, ref rule, 0) >= 0) return;
                // a file takes only a file's rights: the kernel says so with EINVAL
                if (Marshal.GetLastPInvokeError() == Invalid && (access & FileRights) != 0)
                {
                    rule.Allowed = access & FileRights;
                    if (syscall(Add, ruleset, PathBeneathRule, ref rule, 0) >= 0) return;
                }
                throw new InvalidOperationException($"Landlock refused {path} (errno {Marshal.GetLastPInvokeError()})");
            }
            finally { close(at); }
        }
    }
}
