using Newtonsoft.Json.Linq;
using PLang.Attributes;
using PLang.Building.Model;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text.RegularExpressions;

namespace PLang.Modules.WebserverModule
{
	public record EffectSummary(
		SortedSet<string> DbWrites, SortedSet<string> Files, SortedSet<string> External,
		SortedSet<string> Costs, SortedSet<string> Opaque, SortedSet<string> Unknown)
	{
		public bool Writes => DbWrites.Count > 0 || Files.Count > 0;

		public static EffectSummary Empty() => new(new(StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.Ordinal),
			new(StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.Ordinal));

		public string Tag()
		{
			var tags = new List<string>();
			if (Writes) tags.Add("changes data");
			if (External.Count > 0) tags.Add("external");
			if (Costs.Count > 0) tags.Add("costs");
			if (Opaque.Count > 0) tags.Add("opaque");
			if (Unknown.Count > 0) tags.Add("unknown");
			return tags.Count == 0 ? "read" : string.Join("; ", tags);
		}
	}

	// A goal a step calls: where the builder said it is, and the name it is called by.
	public record GoalCall(string? Path, string? Name);

	public record StepInfo(string Module, string? Function, string? Sql, string? SqlFile, string? Table, string? DataSource, List<GoalCall> SubGoals);

	// Computes what a goal changes by reading the structured step files the builder wrote (.pr),
	// following calls into sub goals. What a module method does is declared on the method with [Effect],
	// the only analysis done here is of SQL text, for the methods marked FromSql. Nothing reads goal text.
	public class GoalEffects
	{
		private const int MaxDepth = 8;

		private static readonly Regex WriteSql = new(
			@"\b(?<kind>insert\s+(?:or\s+\w+\s+)?into|replace\s+into|update\s+(?:or\s+\w+\s+)?(?=\[?""?`?\w+\]?""?`?\s+set\b)|delete\s+from|create\s+table(?:\s+if\s+not\s+exists)?|alter\s+table|drop\s+table(?:\s+if\s+exists)?)\s*\[?""?`?(?<table>\w+)",
			RegexOptions.IgnoreCase | RegexOptions.Compiled);

		private static readonly ConcurrentDictionary<string, (DateTime Written, StepInfo Info)> StepCache = new();
		private static readonly ConcurrentDictionary<string, Effects?> DeclaredCache = new();
		internal static int StepCacheCount => StepCache.Count;
		internal static int DeclaredCacheCount => DeclaredCache.Count;

		private readonly Func<string, Goal?> getGoalByPrPath;
		private readonly Func<string, string, string?> readSqlFile;
		private readonly Func<Goal, string, Goal?> getGoalByName;

		public GoalEffects(Func<string, Goal?> getGoalByPrPath, Func<string, string, string?> readSqlFile, Func<Goal, string, Goal?> getGoalByName)
		{
			this.getGoalByPrPath = getGoalByPrPath;
			this.readSqlFile = readSqlFile;
			this.getGoalByName = getGoalByName;
		}

		public EffectSummary Analyze(Goal goal)
		{
			var summary = EffectSummary.Empty();
			Walk(goal, summary, new HashSet<string>(), 0);
			return summary;
		}

		private void Walk(Goal goal, EffectSummary summary, HashSet<string> visited, int depth)
		{
			if (depth > MaxDepth || !visited.Add(goal.RelativePrPath ?? goal.GoalName)) return;

			foreach (var step in goal.GoalSteps)
			{
				var info = ReadStep(step.AbsolutePrFilePath);
				if (info == null) continue;

				Apply(info, goal, summary);

				var errorHandlerCalls = (step.ErrorHandlers ?? new())
					.Where(handler => handler.GoalToCall != null)
					.Select(handler => new GoalCall(handler.GoalToCall!.Path, handler.GoalToCall.Name));
				foreach (var call in info.SubGoals.Concat(errorHandlerCalls))
				{
					Follow(call, goal, summary, visited, depth);
				}
			}
		}

		// A call that cannot be followed can do anything, so the route is never said to change nothing.
		private void Follow(GoalCall call, Goal goal, EffectSummary summary, HashSet<string> visited, int depth)
		{
			var subGoal = string.IsNullOrEmpty(call.Path) ? null : getGoalByPrPath(call.Path);
			// the engine finds a goal by its name when the path is wrong or missing
			if (subGoal == null && !string.IsNullOrWhiteSpace(call.Name) && !call.Name.Contains('%')) subGoal = getGoalByName(goal, call.Name);

			if (subGoal == null) summary.Unknown.Add($"call {call.Name ?? call.Path}");
			else Walk(subGoal, summary, visited, depth + 1);
		}

		private void Apply(StepInfo info, Goal goal, EffectSummary summary)
		{
			var name = info.Module.Substring(info.Module.LastIndexOf('.') + 1).Replace("Module", "") + (info.Function == null ? "" : "." + info.Function);
			var declared = Declared(info.Module, info.Function);
			if (declared == null)
			{
				summary.Unknown.Add(name);
				return;
			}

			var effects = declared.Value;
			if (effects.HasFlag(Effects.WritesData) || effects.HasFlag(Effects.FromSql))
			{
				AddDbWrites(info, name, goal, summary, effects.HasFlag(Effects.FromSql));
			}
			if (effects.HasFlag(Effects.WritesFiles)) summary.Files.Add(name);
			if (effects.HasFlag(Effects.External)) summary.External.Add(name);
			if (effects.HasFlag(Effects.Costs)) summary.Costs.Add(name);
			if (effects.HasFlag(Effects.Opaque)) summary.Opaque.Add(name);
		}

		private void AddDbWrites(StepInfo info, string name, Goal goal, EffectSummary summary, bool fromSql)
		{
			var sql = info.Sql;
			if (sql == null && info.SqlFile != null) sql = readSqlFile(info.SqlFile, goal.AbsoluteGoalFolderPath);

			var found = false;
			if (!string.IsNullOrEmpty(sql))
			{
				foreach (Match match in WriteSql.Matches(sql))
				{
					var kind = match.Groups["kind"].Value.Trim().ToLowerInvariant().Split(' ')[0];
					summary.DbWrites.Add($"{info.DataSource ?? "data"}.{match.Groups["table"].Value} ({kind})");
					found = true;
				}
			}

			if (found) return;
			if (fromSql)
			{
				if (string.IsNullOrEmpty(sql)) summary.Unknown.Add(name + " (sql not known at build)");
				return;
			}

			summary.DbWrites.Add($"{info.DataSource ?? "data"}.{info.Table ?? "?"} ({name})");
		}

		private static Effects? Declared(string module, string? function)
		{
			var key = module + "|" + function;
			if (DeclaredCache.TryGetValue(key, out var cached)) return cached;

			Effects? result = null;
			var type = typeof(EffectAttribute).Assembly.GetType(module + ".Program");
			if (type != null)
			{
				var methodLevel = function == null ? new List<Effects>() : type
					.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
					.Where(m => m.Name == function)
					.Select(m => m.GetCustomAttribute<EffectAttribute>()?.Effects)
					.Where(e => e != null)
					.Select(e => e!.Value)
					.ToList();

				result = methodLevel.Count > 0
					? methodLevel.Aggregate(Effects.None, (all, e) => all | e)
					: type.GetCustomAttribute<EffectAttribute>()?.Effects;
			}

			DeclaredCache[key] = result;
			return result;
		}

		private StepInfo? ReadStep(string? path)
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;

			var written = File.GetLastWriteTimeUtc(path);
			if (StepCache.TryGetValue(path, out var cached) && cached.Written == written) return cached.Info;

			var info = Parse(JObject.Parse(File.ReadAllText(path)));
			if (info != null) StepCache[path] = (written, info);
			return info;
		}

		private StepInfo? Parse(JObject pr)
		{
			var moduleType = pr["ModuleType"]?.ToString();
			if (moduleType == null) return null;

			var function = pr["Function"] as JObject;
			var parameters = function?["Parameters"] as JArray ?? new JArray();

			string? Param(string name) => (parameters
				.OfType<JObject>()
				.FirstOrDefault(p => string.Equals(p["Name"]?.ToString(), name, StringComparison.OrdinalIgnoreCase)))?["Value"]?.ToString();

			var validSql = (pr["Properties"] as JObject)?["IsValidSql"];
			var firstValidSql = validSql is JArray validSqlList ? validSqlList.FirstOrDefault() : validSql;
			var dataSource = (firstValidSql as JObject)?["DataSourceName"]?.ToString()
				?? Param("dataSourceName")
				?? (parameters.OfType<JObject>().FirstOrDefault(p => p["Name"]?.ToString() == "dataSourceNames")?["Value"] as JArray)?.FirstOrDefault()?.ToString();

			var subGoals = new List<GoalCall>();
			foreach (var parameter in parameters.OfType<JObject>())
			{
				var value = parameter["Value"];
				// a goal to call written as its name only
				if (value?.Type == JTokenType.String && parameter["Type"]?.ToString().EndsWith("GoalToCallInfo") == true)
				{
					subGoals.Add(new GoalCall(null, value.ToString()));
				}
				else if (value is JObject goalToCall && goalToCall["Name"] != null && parameter["Type"]?.ToString().EndsWith("GoalToCallInfo") == true)
				{
					subGoals.Add(new GoalCall(goalToCall["Path"]?.ToString(), goalToCall["Name"]!.ToString()));
				}
				else
				{
					CollectGoalCalls(value, subGoals);
				}
			}

			return new StepInfo(moduleType, function?["Name"]?.ToString(), Param("sql"), Param("fileName"),
				Param("tableName") ?? Param("table"), dataSource, subGoals);
		}

		// Goals to call inside a parameter, e.g. the goal of a mock or of each branch of a condition.
		private static void CollectGoalCalls(JToken? token, List<GoalCall> calls)
		{
			if (token is JObject obj)
			{
				var path = obj["Path"]?.ToString();
				var name = obj["Name"]?.ToString();
				if (path != null && path.EndsWith(".pr")) calls.Add(new GoalCall(path, name));
				foreach (var property in obj.Properties())
				{
					if (property.Name.StartsWith("GoalToCall", StringComparison.OrdinalIgnoreCase) && property.Value is JObject inner
						&& string.IsNullOrEmpty(inner["Path"]?.ToString()) && !string.IsNullOrEmpty(inner["Name"]?.ToString()))
					{
						calls.Add(new GoalCall(null, inner["Name"]!.ToString()));
					}
					CollectGoalCalls(property.Value, calls);
				}
			}
			else if (token is JArray array)
			{
				foreach (var item in array) CollectGoalCalls(item, calls);
			}
		}
	}
}
