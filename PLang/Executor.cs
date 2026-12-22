namespace PLang
{
	/// <summary>
	/// The command line's run: the root app at <c>/</c>, its stores in the user's app data folder, the terminal's owner;
	/// the app in the folder the line starts in is started from it, as a sub app, by the <c>app.start</c> action the line
	/// is read into.
	/// </summary>
	public class Executor
	{
		private readonly string startupDirectory;

		public Executor(string startupDirectory)
		{
			this.startupDirectory = startupDirectory;
		}

		public async Task<global::app.data.@this> Start(string[] args, CancellationToken cancellationToken = default)
		{
			// where the user's app data is kept, there yet or not (unverified: a folder not made yet is still answered).
			// With none, or one that isn't a whole path, the root has nowhere to keep its key: no app is made, so the refusal
			// is thrown, never a key kept in the folder the line starts in
			var data = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
			if (!global::app.Utils.PathHelper.IsPathFullyQualified(data))
				throw new global::app.error.AppException(new global::app.error.@this(
					$"there is no app data folder to keep plang's key in: the system answers '{data}' for it, which is no whole path (on Linux it is XDG_DATA_HOME, else .local/share in HOME)",
					"NoAppDataFolder", 500));

			// the perimeter's strings, paths once here: the root's folder, the one its stores' folder is in, the folder the
			// line starts in
			var type = new global::app.type.@this("path", typeof(global::app.type.item.path.file.@this), "file");
			var root = new global::app.type.item.path.file.@this("/", type);
			// that one is itself in a folder of the stores' name, where no app is ever made: so no app's own stores are the root's
			var parent = new global::app.type.item.path.file.@this(data, type)
				.Combine("plang").Combine(global::app.store.@this.Folder).Combine("root");
			var folder = new global::app.type.item.path.file.@this(startupDirectory, type);

			// the line, read first: the run it says (a build, a test run, else a run) is the root's from its birth. A line it
			// can't read is the run's answer, the argument named, answered by a root born from no words, that only runs
			global::app.module.line.@this? line = null;
			global::app.error.AppException? refused = null;
			try { line = new global::app.module.line.@this(args); }
			catch (global::app.error.AppException ex) { refused = ex; }

			// the root is the one terminal owner: made with no wiring, it binds the console, and the app it starts reads and
			// writes through it
			await using var app = new global::app.@this(root, new global::app.origin.code(global::app.Wiring.none, parent,
				line ?? new global::app.module.line.@this([])));
			var context = app.actor.list.User.Context;
			if (line is null) return context.Error(refused!.Error);

			// its input is real stdin when a person is at it; a test run has none, so an ask in it reads an empty input
			// and fails fast, never waiting on the terminal
			var person = app.Mode.Value != global::app.Mode.Test;
			global::app.@this.WireConsoleChannels(app.actor.list.System, interactiveInput: person);
			global::app.@this.WireConsoleChannels(app.actor.list.User, interactiveInput: person);
			// the run's cancellation cancels its actors: their tasks end Cancelled, as `cancel %task%` ends one
			using var cancelled = cancellationToken.Register(() => { foreach (var actor in app.actor.list.Items()) actor.Cancel(); });

			var start = new global::app.module.start(folder, line, context);
			return await new global::app.goal.step.action.composed.@this(start, context).Start(context);
		}
	}
}
