using Microsoft.Data.Sqlite;
using PLang.Building.Model;

namespace PLang.Runtime
{
	/// <summary>
	/// Counts the steps and goal runs of the app, e.g. to charge for a hosted app. On when plang is started with
	/// --usage. Counted in memory and written about once a minute, and when the process ends, to
	/// .db/plang/usage.sqlite, which the app reads (and only reads) as the datasource `usage`.
	/// </summary>
	public static class UsageCounter
	{
		public const string DataSourceName = "usage";

		public const string CreateTable = """
			CREATE TABLE IF NOT EXISTS usage (
				hour datetime NOT NULL,
				path TEXT NOT NULL,
				goal TEXT NOT NULL,
				module TEXT NOT NULL,
				steps INTEGER NOT NULL DEFAULT 0,
				runs INTEGER NOT NULL DEFAULT 0,
				PRIMARY KEY (hour, path, goal, module)
			)
			""";

		private static readonly TimeSpan FlushEvery = TimeSpan.FromMinutes(1);
		private static readonly object CountLock = new();
		private static readonly object WriteLock = new();
		private static Dictionary<(string Database, string Hour, string Path, string Goal, string Module), (long Steps, long Runs)> counts = new();
		private static Timer? timer;

		public static bool Enabled { get; private set; }

		public static void Enable()
		{
			if (Enabled) return;
			Enabled = true;
			timer = new Timer(_ => Flush(), null, FlushEvery, FlushEvery);
			AppDomain.CurrentDomain.ProcessExit += (_, _) => Flush();
		}

		public static string DatabasePath(string rootDirectory) => Path.Join(rootDirectory, ".db", "plang", "usage.sqlite");

		public static void Step(string rootDirectory, Goal goal, GoalStep step) => Add(rootDirectory, goal, step.ModuleType?.Replace("PLang.Modules.", "") ?? "", 1, 0);

		public static void GoalRun(string rootDirectory, Goal goal) => Add(rootDirectory, goal, "", 0, 1);

		private static void Add(string rootDirectory, Goal goal, string module, long steps, long runs)
		{
			if (!Enabled || goal.IsSystem) return;

			var path = (goal.RelativeGoalPath ?? "").Replace('\\', '/');
			var key = (DatabasePath(rootDirectory), DateTime.UtcNow.ToString("yyyy-MM-dd HH:00:00"), path, goal.GoalName, module);
			lock (CountLock)
			{
				counts.TryGetValue(key, out var count);
				counts[key] = (count.Steps + steps, count.Runs + runs);
			}
		}

		/// <summary>
		/// Creates the database and its table when they are not there, so it can be read before anything is counted. The
		/// file alone is not enough: a build leaves it empty.
		/// </summary>
		public static void EnsureDatabase(string database)
		{
			lock (WriteLock)
			{
				using var connection = Open(database);
			}
		}

		public static void Flush()
		{
			lock (WriteLock)
			{
				Dictionary<(string Database, string Hour, string Path, string Goal, string Module), (long Steps, long Runs)> pending;
				lock (CountLock)
				{
					pending = counts;
					counts = new();
				}

				foreach (var database in pending.GroupBy(p => p.Key.Database))
				{
					try
					{
						Write(database.Key, database);
					}
					catch (Exception ex)
					{
						Console.Error.WriteLine($"Could not write usage to {database.Key}, trying again later: {ex.Message}");
						lock (CountLock)
						{
							foreach (var row in database)
							{
								counts.TryGetValue(row.Key, out var count);
								counts[row.Key] = (count.Steps + row.Value.Steps, count.Runs + row.Value.Runs);
							}
						}
					}
				}
			}
		}

		private static void Write(string database, IEnumerable<KeyValuePair<(string Database, string Hour, string Path, string Goal, string Module), (long Steps, long Runs)>> rows)
		{
			using var connection = Open(database);
			using var transaction = connection.BeginTransaction();
			foreach (var row in rows)
			{
				using var command = connection.CreateCommand();
				command.Transaction = transaction;
				// adds to the row, as another process of the app may count into the same hour
				command.CommandText = """
					INSERT INTO usage (hour, path, goal, module, steps, runs) VALUES ($hour, $path, $goal, $module, $steps, $runs)
					ON CONFLICT (hour, path, goal, module) DO UPDATE SET steps = steps + excluded.steps, runs = runs + excluded.runs
					""";
				command.Parameters.AddWithValue("$hour", row.Key.Hour);
				command.Parameters.AddWithValue("$path", row.Key.Path);
				command.Parameters.AddWithValue("$goal", row.Key.Goal);
				command.Parameters.AddWithValue("$module", row.Key.Module);
				command.Parameters.AddWithValue("$steps", row.Value.Steps);
				command.Parameters.AddWithValue("$runs", row.Value.Runs);
				command.ExecuteNonQuery();
			}
			transaction.Commit();
		}

		private static SqliteConnection Open(string database)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(database)!);
			var connection = new SqliteConnection($"Data Source={database};Pooling=False");
			connection.Open();
			using var command = connection.CreateCommand();
			command.CommandText = CreateTable;
			command.ExecuteNonQuery();
			return connection;
		}
	}
}
