using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using PLang.Building.Model;
using PLang.Interfaces;
using PLang.Utils;
using System.Security.Cryptography;

namespace PLang.Building
{
	/// <summary>A step a build would build, and why. Step is null for a goal whose steps are all built but that is built again.</summary>
	public record StepToBuild(Goal Goal, GoalStep? Step, string Reason);

	/// <summary>
	/// What `plang build --dry-run` reports. It reads the goal files and the .pr files that are there, the way the build
	/// decides what to build, and writes nothing and asks no llm. What a build only finds out while it builds is not here:
	/// a step whose sql no longer fits the database, or whose goal to call is gone, builds and then fails.
	/// </summary>
	public class BuildDryRun(IPLangFileSystem fileSystem, MethodHelper methodHelper)
	{
		public List<StepToBuild> Check(IEnumerable<Goal> goals, HashSet<string> goalPaths)
		{
			var result = new List<StepToBuild>();
			foreach (var goal in goals)
			{
				if (!fileSystem.File.Exists(goal.AbsolutePrFilePath))
				{
					result.AddRange(goal.GoalSteps.Select(step => new StepToBuild(goal, step, "no .pr: the goal has not been built")));
					continue;
				}

				Goal? built = null;
				var stepsToBuild = 0;
				foreach (var step in goal.GoalSteps)
				{
					built ??= JsonHelper.ParseFilePath<Goal>(fileSystem, goal.AbsolutePrFilePath);
					var reason = ReasonToBuild(goal, step, built, goalPaths);
					if (reason == null) continue;

					stepsToBuild++;
					result.Add(new StepToBuild(goal, step, reason));
				}

				if (stepsToBuild == 0 && goal.HasChanged)
				{
					result.Add(new StepToBuild(goal, null, "goal changed: its text differs from the built one, no step changed"));
				}
			}
			return result;
		}

		private string? ReasonToBuild(Goal goal, GoalStep step, Goal? built, HashSet<string> goalPaths)
		{
			if (GoalBuilder.ShouldRebuild(step)) return "--rebuild names this step";

			if (string.IsNullOrEmpty(step.PrFileName))
			{
				return built?.GoalSteps.Any(p => p.Text == step.Text) == true
					? "no .pr: the step's file is missing"
					: "step text changed, or a new step";
			}

			if (step.HasChanged)
			{
				var sameLine = built?.GoalSteps.Any(p => p.Text == step.Text && p.LineNumber == step.LineNumber) == true;
				return sameLine ? "step text differs from its .pr" : "step moved to another line";
			}

			var (function, error) = step.GetFunction(fileSystem);
			if (function == null) return "no .pr: the step's file is missing or cannot be read";
			if (error != null) return $"the .pr is not valid: {FirstLine(error.Message)}";

			var (_, _, invalid) = methodHelper.ValidateFunctions(step, null);
			if (invalid != null) return $"the function no longer fits its module: {FirstLine(invalid.Message)}";

			var csFile = ChangedCSharpFile(fileSystem, goal, step);
			if (csFile != null) return csFile.Value.Reason;

			if (CallsMissingGoalPath(step, goalPaths)) return "dependency: it calls a goal that is in another file now";
			return null;
		}

		/// <summary>
		/// The C# file of a `run File.cs` step, when it is not the one the step was built from (or is gone), so the step is
		/// to be built again. Path is null when the file is gone.
		/// </summary>
		public static (string FileName, string? Path, string Reason)? ChangedCSharpFile(IPLangFileSystem fileSystem, Goal goal, GoalStep step)
		{
			if (CSharpFileOf(fileSystem, goal, step) is not var (fileName, path, hash)) return null;
			if (path != null && Convert.ToBase64String(SHA256.HashData(fileSystem.File.ReadAllBytes(path))) == hash) return null;
			return (fileName, path, $"the C# file {fileName} changed");
		}

		/// <summary>True when a `run File.cs` step has its .cs but not the .dll compiled from it.</summary>
		public static bool LacksDll(IPLangFileSystem fileSystem, Goal goal, GoalStep step)
		{
			return CSharpFileOf(fileSystem, goal, step) is (_, { } path, _) && !fileSystem.File.Exists(path.Replace(".cs", ".dll"));
		}

		private static (string FileName, string? Path, string Hash)? CSharpFileOf(IPLangFileSystem fileSystem, Goal goal, GoalStep step)
		{
			if (step.PrFile is not JObject pr || pr["Function"]?["Name"]?.ToString() != "RunFileCode") return null;

			var implementation = (pr["Function"]?["Parameters"] as JArray)?.FirstOrDefault(p => p["Name"]?.ToString() == "implementation")?["Value"];
			var fileName = implementation?["FileName"]?.ToString();
			var hash = implementation?["Hash"]?.ToString();
			if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(hash)) return null;

			var path = new[] { fileSystem.Path.Join(goal.AbsoluteGoalFolderPath, fileName), fileSystem.Path.Join(fileSystem.RootDirectory, fileName) }
				.FirstOrDefault(fileSystem.File.Exists);
			return (fileName, path, hash);
		}

		/// <summary>True when the built step names a goal by a .pr path that no goal has.</summary>
		public static bool CallsMissingGoalPath(GoalStep step, HashSet<string> goalPaths)
		{
			return step.PrFile is JObject pr && pr["Function"]?["Parameters"] is JArray parameters
				&& parameters.Descendants().OfType<JProperty>().Any(property => property.Name == "Path"
					&& property.Value.Type == JTokenType.String && property.Value.ToString().EndsWith(".pr", StringComparison.OrdinalIgnoreCase)
					&& property.Parent?["Name"] != null && !goalPaths.Contains(property.Value.ToString().AdjustPathToOs()));
		}

		private static string FirstLine(string? text) => (text ?? "").ReplaceLineEndings(" ").Trim().MaxLength(160);

		/// <summary>The report: how much a build would do, then each goal with its steps and the reason for each.</summary>
		public static void Report(ILogger logger, List<StepToBuild> toBuild, IReadOnlyCollection<Goal> goals)
		{
			var allSteps = goals.Sum(g => g.GoalSteps.Count);
			var goalCount = toBuild.Select(p => p.Goal).Distinct().Count();
			var stepCount = toBuild.Count(p => p.Step != null);
			if (toBuild.Count == 0)
			{
				logger.LogInformation($"Dry run: nothing to build, {allSteps} steps in {goals.Count} goals are built.");
				return;
			}

			logger.LogInformation($"Dry run: {stepCount} of {allSteps} steps in {goalCount} of {goals.Count} goals would be built.");
			foreach (var group in toBuild.GroupBy(p => p.Goal))
			{
				logger.LogInformation($"{group.Key.RelativeGoalPath} - {group.Key.GoalName}");
				foreach (var item in group)
				{
					var line = item.Step == null ? "goal" : $"line {item.Step.LineNumber}";
					var text = item.Step == null ? "" : $" `{item.Step.Text.ReplaceLineEndings(" ").Trim().MaxLength(60)}`";
					logger.LogInformation($"  {line}:{text} {item.Reason}");
				}
			}
		}
	}
}
