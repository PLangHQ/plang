using Microsoft.Data.Sqlite;
using PLang.Building.Model;

namespace PLang.Runtime
{
	/// <summary>
	/// Counts the steps and goal runs of the app, e.g. to charge for a hosted app, and the llm calls of the app and of
	/// its build. On when plang is started with --usage. Counted in memory and written about once a minute, and when the
	/// process ends, to .db/plang/__usage__.sqlite, which the app reads (and only reads) as the datasource
	/// `plang/__usage__`, tables usage and llm.
	/// </summary>
	public static class UsageCounter
	{
		// a reserved name, so an app's own datasource (e.g. one called usage) never stands in its way
		public const string DataSourceName = "plang/__usage__";

		public const string CreateTable = """
			CREATE TABLE IF NOT EXISTS usage (
				hour datetime NOT NULL,
				path TEXT NOT NULL,
				goal TEXT NOT NULL,
				module TEXT NOT NULL,
				steps INTEGER NOT NULL DEFAULT 0,
				runs INTEGER NOT NULL DEFAULT 0,
				entries INTEGER NOT NULL DEFAULT 0,
				ms REAL NOT NULL DEFAULT 0,
				PRIMARY KEY (hour, path, goal, module)
			)
			""";

		public const string CreateLlmTable = """
			CREATE TABLE IF NOT EXISTS llm (
				hour datetime NOT NULL,
				kind TEXT NOT NULL,
				model TEXT NOT NULL,
				calls INTEGER NOT NULL DEFAULT 0,
				input_tokens INTEGER NOT NULL DEFAULT 0,
				cached_tokens INTEGER NOT NULL DEFAULT 0,
				output_tokens INTEGER NOT NULL DEFAULT 0,
				cost_micro_usd INTEGER NOT NULL DEFAULT 0,
				PRIMARY KEY (hour, kind, model)
			)
			""";

		private static Dictionary<LlmKey, LlmCount> llmCounts = new();
		private static bool building;

		private record struct LlmKey(string Database, string Hour, string Model);
		private record struct LlmCount(long Calls, long Input, long Cached, long Output, long Cost)
		{
			public static LlmCount operator +(LlmCount a, LlmCount b) => new(a.Calls + b.Calls, a.Input + b.Input, a.Cached + b.Cached, a.Output + b.Output, a.Cost + b.Cost);
		}

		/// <summary>
		/// Counts a call to an llm service, one that was made, not an answer read from the cache. Input tokens include the
		/// cached ones. Tokens are 0 for a service that does not tell them; cost is in millionths of a dollar, when told.
		/// </summary>
		public static void Llm(string rootDirectory, string? model, long inputTokens = 0, long cachedTokens = 0, long outputTokens = 0, long cost = 0)
		{
			if (!Enabled) return;
			var key = new LlmKey(DatabasePath(rootDirectory), DateTime.UtcNow.ToString("yyyy-MM-dd HH:00:00"), model ?? "");
			Add(key, new LlmCount(1, inputTokens, cachedTokens, outputTokens, cost));
		}

		private static void Add(LlmKey key, LlmCount count)
		{
			lock (CountLock)
			{
				llmCounts.TryGetValue(key, out var existing);
				llmCounts[key] = existing + count;
			}
		}

		// columns added to a table made by an earlier version
		private static readonly Dictionary<string, string> AddedColumns = new()
		{
			["entries"] = "INTEGER NOT NULL DEFAULT 0",
			["ms"] = "REAL NOT NULL DEFAULT 0"
		};

		private static readonly TimeSpan FlushEvery = TimeSpan.FromMinutes(1);
		private static readonly object CountLock = new();
		private static readonly object WriteLock = new();
		private static Dictionary<Key, Count> counts = new();
		private static Timer? timer;

		private record struct Key(string Database, string Hour, string Path, string Goal, string Module);
		private record struct Count(long Steps, long Runs, long Entries, double Ms)
		{
			public static Count operator +(Count a, Count b) => new(a.Steps + b.Steps, a.Runs + b.Runs, a.Entries + b.Entries, a.Ms + b.Ms);
		}

		// The step or goal run the code is in, so the time of what it calls can be told apart from its own.
		private static readonly AsyncLocal<Measure?> current = new();

		public sealed class Measure : IDisposable
		{
			private readonly Key key;
			private readonly bool isStep;
			private readonly Measure? caller;
			private readonly long started = System.Diagnostics.Stopwatch.GetTimestamp();
			private long calledTicks;

			internal Measure(string rootDirectory, Goal goal, string module, bool isStep, bool isEntry)
			{
				key = new Key(DatabasePath(rootDirectory), DateTime.UtcNow.ToString("yyyy-MM-dd HH:00:00"),
					(goal.RelativeGoalPath ?? "").Replace('\\', '/'), goal.GoalName, module);
				this.isStep = isStep;
				// nothing waits for an entry, e.g. a request that came in while a step of the app was running
				caller = isEntry ? null : current.Value;
				current.Value = this;
				Add(key, isStep ? new Count(1, 0, 0, 0) : new Count(0, 1, isEntry ? 1 : 0, 0));
			}

			public void Dispose()
			{
				var elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - started;
				// a step is timed without the goals and steps it runs, a goal run with all of them
				var ticks = isStep ? Math.Max(0, elapsed - Interlocked.Read(ref calledTicks)) : elapsed;
				Add(key, new Count(0, 0, 0, ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency));
				if (caller != null) Interlocked.Add(ref caller.calledTicks, elapsed);
				current.Value = caller;
			}
		}

		public static bool Enabled { get; private set; }

		/// <summary>A build counts its llm calls only, not the goals and steps it runs.</summary>
		public static void Enable(bool build = false)
		{
			if (Enabled) return;
			building = build;
			Enabled = true;
			timer = new Timer(_ => Flush(), null, FlushEvery, FlushEvery);
			AppDomain.CurrentDomain.ProcessExit += (_, _) => Flush();
		}

		public static string DatabasePath(string rootDirectory) => Path.Join(rootDirectory, ".db", "plang", "__usage__.sqlite");

		// 0.1.19.208-.210 called the file usage.sqlite; its counts move along. A build can have left the new file empty.
		private static void TakeOverEarlierFile(string database)
		{
			var earlier = Path.Join(Path.GetDirectoryName(database), "usage.sqlite");
			if (!File.Exists(earlier)) return;
			if (File.Exists(database) && new FileInfo(database).Length > 0) return;
			File.Move(earlier, database, overwrite: true);
		}

		/// <summary>Counts a step and times it until disposed. Null when nothing is counted.</summary>
		public static Measure? Step(string rootDirectory, Goal goal, GoalStep step)
		{
			if (!Enabled || building || goal.IsSystem) return null;
			return new Measure(rootDirectory, goal, step.ModuleType?.Replace("PLang.Modules.", "") ?? "", true, false);
		}

		/// <summary>Counts a goal run and times it until disposed. An entry is a run no goal waits on.</summary>
		public static Measure? GoalRun(string rootDirectory, Goal goal, bool isEntry)
		{
			if (!Enabled || building || goal.IsSystem) return null;
			return new Measure(rootDirectory, goal, "", false, isEntry);
		}

		private static void Add(Key key, Count count)
		{
			lock (CountLock)
			{
				counts.TryGetValue(key, out var existing);
				counts[key] = existing + count;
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
				Dictionary<Key, Count> pending;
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
						foreach (var row in database) Add(row.Key, row.Value);
					}
				}

				Dictionary<LlmKey, LlmCount> pendingLlm;
				lock (CountLock)
				{
					pendingLlm = llmCounts;
					llmCounts = new();
				}

				foreach (var database in pendingLlm.GroupBy(p => p.Key.Database))
				{
					try
					{
						WriteLlm(database.Key, database);
					}
					catch (Exception ex)
					{
						Console.Error.WriteLine($"Could not write llm usage to {database.Key}, trying again later: {ex.Message}");
						foreach (var row in database) Add(row.Key, row.Value);
					}
				}
			}
		}

		private static void WriteLlm(string database, IEnumerable<KeyValuePair<LlmKey, LlmCount>> rows)
		{
			using var connection = Open(database);
			using var transaction = connection.BeginTransaction();
			foreach (var row in rows)
			{
				using var command = connection.CreateCommand();
				command.Transaction = transaction;
				command.CommandText = """
					INSERT INTO llm (hour, kind, model, calls, input_tokens, cached_tokens, output_tokens, cost_micro_usd)
					VALUES ($hour, $kind, $model, $calls, $input, $cached, $output, $cost)
					ON CONFLICT (hour, kind, model) DO UPDATE SET calls = calls + excluded.calls, input_tokens = input_tokens + excluded.input_tokens,
						cached_tokens = cached_tokens + excluded.cached_tokens, output_tokens = output_tokens + excluded.output_tokens,
						cost_micro_usd = cost_micro_usd + excluded.cost_micro_usd
					""";
				command.Parameters.AddWithValue("$hour", row.Key.Hour);
				command.Parameters.AddWithValue("$kind", building ? "build" : "run");
				command.Parameters.AddWithValue("$model", row.Key.Model);
				command.Parameters.AddWithValue("$calls", row.Value.Calls);
				command.Parameters.AddWithValue("$input", row.Value.Input);
				command.Parameters.AddWithValue("$cached", row.Value.Cached);
				command.Parameters.AddWithValue("$output", row.Value.Output);
				command.Parameters.AddWithValue("$cost", row.Value.Cost);
				command.ExecuteNonQuery();
			}
			transaction.Commit();
		}

		private static void Write(string database, IEnumerable<KeyValuePair<Key, Count>> rows)
		{
			using var connection = Open(database);
			using var transaction = connection.BeginTransaction();
			foreach (var row in rows)
			{
				using var command = connection.CreateCommand();
				command.Transaction = transaction;
				// adds to the row, as another process of the app may count into the same hour
				command.CommandText = """
					INSERT INTO usage (hour, path, goal, module, steps, runs, entries, ms) VALUES ($hour, $path, $goal, $module, $steps, $runs, $entries, $ms)
					ON CONFLICT (hour, path, goal, module) DO UPDATE SET steps = steps + excluded.steps, runs = runs + excluded.runs,
						entries = entries + excluded.entries, ms = ms + excluded.ms
					""";
				command.Parameters.AddWithValue("$entries", row.Value.Entries);
				command.Parameters.AddWithValue("$ms", row.Value.Ms);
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
			TakeOverEarlierFile(database);
			var connection = new SqliteConnection($"Data Source={database};Pooling=False");
			connection.Open();
			using var command = connection.CreateCommand();
			command.CommandText = CreateTable;
			command.ExecuteNonQuery();
			command.CommandText = CreateLlmTable;
			command.ExecuteNonQuery();

			var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			command.CommandText = "SELECT name FROM pragma_table_info('usage')";
			using (var reader = command.ExecuteReader())
			{
				while (reader.Read()) columns.Add(reader.GetString(0));
			}
			foreach (var column in AddedColumns.Where(p => !columns.Contains(p.Key)))
			{
				command.CommandText = $"ALTER TABLE usage ADD COLUMN {column.Key} {column.Value}";
				command.ExecuteNonQuery();
			}
			return connection;
		}
	}
}
