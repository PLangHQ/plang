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
			// the perimeter's strings, paths once here: the root's folder, its stores, the folder the line starts in
			var type = new global::app.type.@this("path", typeof(global::app.type.item.path.file.@this), "file");
			var root = new global::app.type.item.path.file.@this("/", type);
			var store = new global::app.type.item.path.file.@this(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), type).Combine("plang");
			var folder = new global::app.type.item.path.file.@this(startupDirectory, type);

			// the root is the one interactive terminal owner: made with no wiring, it binds real stdin, and the app it
			// starts reads and writes through it
			await using var app = new global::app.@this(root, new global::app.origin.code(global::app.Wiring.none, store));
			global::app.@this.WireDefaultConsoleChannels(app.actor.list.System);
			global::app.@this.WireDefaultConsoleChannels(app.actor.list.User);
			// the run's cancellation cancels its actors: their tasks end Cancelled, as `cancel %task%` ends one
			using var cancelled = cancellationToken.Register(() => { foreach (var actor in app.actor.list.Items()) actor.Cancel(); });

			var context = app.actor.list.User.Context;
			// a line it can't read is the run's answer, the argument named
			global::app.module.start start;
			try { start = new global::app.module.start(folder, new global::app.module.line.@this(args, context), context); }
			catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
			return await new global::app.goal.step.action.composed.@this(start, context).Start(context);
		}
	}
}
