using LightInject;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using OpenAI.Audio;
using PLang.Building.Model;
using PLang.Building.Parsers;
using PLang.Container;
using PLang.Errors;
using PLang.Errors.Builder;
using PLang.Events;
using PLang.Events.Types;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Models;
using PLang.Modules.DbModule;
using PLang.Runtime;
using PLang.Services.LlmService;
using PLang.Utils;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reactive.Concurrency;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using static PLang.Modules.BaseBuilder;
using static PLang.Modules.DbModule.ModuleSettings;

namespace PLang.Building
{

	public interface IGoalBuilder
	{
		Task<IBuilderError?> BuildGoal(IServiceContainer container, Goal goal, PLangContext context, int errorCount = 0, int goalIndex = 0);
		void AddToBuildErrors(IBuilderError buildStepError);

		public List<IBuilderError> BuildErrors { get; init; }
	}


	public class GoalBuilder : IGoalBuilder
	{
		private readonly IPLangFileSystem fileSystem;
		private readonly ILlmServiceFactory llmServiceFactory;
		private readonly ILogger logger;
		private readonly IGoalParser goalParser;
		private readonly IEventRuntime eventRuntime;
		private readonly ITypeHelper typeHelper;
		private readonly PrParser prParser;
		private readonly ISettings settings;
		private readonly ModuleSettings dbSettings;
		private readonly IInstructionBuilder instructionBuilder;
		private readonly VariableHelper variableHelper;
		private readonly MethodHelper methodHelper;
		private readonly IStepBuilder stepBuilder;
		private readonly IBuilderDeciderReport deciderReport;
		private readonly IBuilderDeciderCache deciderCache;
		public List<IBuilderError> BuildErrors { get; init; }
		public GoalBuilder(ILogger logger, IPLangFileSystem fileSystem, ILlmServiceFactory llmServiceFactory,
				IGoalParser goalParser, IStepBuilder stepBuilder, IEventRuntime eventRuntime, ITypeHelper typeHelper, IBuilderDeciderReport deciderReport,
				PrParser prParser, ISettings settings, Modules.DbModule.ModuleSettings dbSettings,
				IInstructionBuilder instructionBuilder, VariableHelper variableHelper, MethodHelper methodHelper,
				IBuilderDeciderCache deciderCache)
		{

			this.deciderCache = deciderCache;
			this.fileSystem = fileSystem;
			this.llmServiceFactory = llmServiceFactory;
			this.logger = logger;
			this.goalParser = goalParser;
			this.stepBuilder = stepBuilder;
			this.deciderReport = deciderReport;
			this.eventRuntime = eventRuntime;
			this.typeHelper = typeHelper;
			this.prParser = prParser;
			this.settings = settings;
			this.dbSettings = dbSettings;
			this.instructionBuilder = instructionBuilder;
			this.variableHelper = variableHelper;
			this.methodHelper = methodHelper;
			BuildErrors = new();
		}



		public async Task<IBuilderError?> BuildGoal(IServiceContainer container, Goal goal, PLangContext context, int errorCount = 0, int goalIndex = 0)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			GroupedBuildErrors groupedBuildErrors = new();

			logger.LogDebug($" - Goal has not change - validating steps {goal.GoalName} - {stopwatch.ElapsedMilliseconds}");
			var realigned = new List<GoalStep>();
			var validationError = await ValidateSteps(goal, realigned);
			logger.LogDebug($" - Done validating steps {goal.GoalName} - {stopwatch.ElapsedMilliseconds}");

			var isBuiltResult = await GoalIsBuilt(goal, validationError, container.GetInstance<IEngine>(), context);
			if (isBuiltResult.Error != null) return isBuiltResult.Error;
			if (isBuiltResult.IsBuilt)
			{
				// Nothing to build, but a step that was listed for another module than its .pr file is
				// written back with the module of its .pr file.
				if (realigned.Count > 0)
				{
					foreach (var step in realigned)
					{
						step.Hash = null;
						step.Hash = JsonConvert.SerializeObject(step, GoalSerializer.Settings).ComputeHash().Hash;
					}
					WriteToGoalPrFile(goal);
				}
				return null;
			}

			logger.LogInformation($"\nStart to build {goal.GoalName} - {goal.RelativeGoalPath}:{goal.GoalSteps.FirstOrDefault()?.LineNumber}");

			// context is shared by every goal in the build, and with --buildparallel by several at
			// once, so a datasource set by one goal leaked into the next and got baked into its
			// .pr. A goal that never named a datasource must resolve to the app default, not to
			// whatever the previous goal happened to use. Setup goals keep it: there the
			// 'create data source' step is meant to apply to the rest of that goal.
			if (!goal.IsSetup) context.DataSource = null;

			// The goal's own GoalInfo is carried over from the previous build. Its description used
			// to be written here, in a request of its own; it is asked for now beside the step
			// properties, after the prefetch below, because both read the same thing, the goal's
			// steps, and nothing in the step loop reads the description.
			Goal? oldGoal = JsonHelper.ParseFilePath<Goal>(fileSystem, goal.AbsolutePrFilePath);
			if (oldGoal != null) goal.GoalInfo = oldGoal.GoalInfo;
			if (goal.IsSetup && oldGoal != null) WarnOnRewrittenSetupSteps(goal, oldGoal);
			logger.LogDebug($" - Run BuildGoal events {goal.GoalName} - {stopwatch.ElapsedMilliseconds}");
			var (vars, buildEventError) = await eventRuntime.RunBuildGoalEvents(EventType.Before, goal);
			if (!ContinueBuildGoal(buildEventError, goal))
			{
				return buildEventError;
			}

			// Building a step is two LLM round trips (pick the module, then fill the function), and
			// the steps of a goal do not feed each other: each one gets its own builder instance.
			// So they can go out at the same time. Opt in with --buildparallel=N, default stays 1.
			// Measured on a six step goal with a cold llm cache: 35995 ms sequential, 8865 ms with
			// --buildparallel=6, so 4.1x. Measure this with a cold cache or the numbers lie: a warm
			// cache serves the sequential run from disk and the gain looks like 2.8x instead.
			var degreeOfParallelism = AppContext.GetData("buildparallel") as int? ?? RegisterStartupParameters.DefaultBuildParallel;
			// An unchanged step that only moved keeps its build under the name for its new position.
			// It still goes through BuildStep below, which validates it and finds it built, but it is
			// not asked about in the prefetch: it has its answer.
			var moved = StepPrFiles.MoveRenumberedSteps(goal, fileSystem, logger);

			var indexesToBuild = new List<int>();
			for (int i = 0; i < goal.GoalSteps.Count; i++)
			{
				if (!ShouldRebuild(goal.GoalSteps[i]) && !goal.GoalSteps[i].HasChanged && goal.GoalSteps[i].IsValid) continue;
				indexesToBuild.Add(i);
			}
			// A step built again with --rebuild asks on its own, so only its requests skip the llm cache, not the
			// requests that answer several steps at once.
			var indexesToPrefetch = indexesToBuild.Where(i => !moved.Contains(i) && !ShouldRebuild(goal.GoalSteps[i])).ToList();

			// One request decides the module for every step about to be built, before any of them
			// build. Each step then reads its answer. A failure here leaves the cache empty and every
			// step asks for itself, which is what happened before this existed.
			await stepBuilder.PrefetchModules(goal, indexesToPrefetch);

			// With the modules and methods known, one more request fills the parameters of every
			// step, so a ten step goal is built in one request instead of ten. A step this cannot
			// answer for builds on its own exactly as before.
			await stepBuilder.PrefetchInstructions(goal, indexesToPrefetch);

			var failedIndexes = new HashSet<int>();
			var stepsBuildStart = DateTime.UtcNow;

			// A setup goal's steps change the build's in memory database in their order (create datasource, create table,
			// add column), so they are built one after the other: built at the same time, `add column` was checked
			// before `create table` had run ("no such table") and a table went into the wrong datasource.
			if (degreeOfParallelism > 1 && indexesToBuild.Count > 1 && !goal.IsSetup)
			{
				var errorsByIndex = new System.Collections.Concurrent.ConcurrentDictionary<int, IBuilderError>();
				using (var gate = new SemaphoreSlim(degreeOfParallelism))
				{
					var tasks = indexesToBuild.Select(async index =>
					{
						await gate.WaitAsync();
						try
						{
							var stepError = await BuildStep(goal, index);
							if (stepError != null) errorsByIndex[index] = stepError;
						}
						finally
						{
							gate.Release();
						}
					});
					await Task.WhenAll(tasks);
				}

				foreach (var index in indexesToBuild)
				{
					if (!errorsByIndex.TryGetValue(index, out var stepError)) continue;
					failedIndexes.Add(index);
					if (!stepError.ContinueBuild) return stepError;
					groupedBuildErrors.Add(stepError);
				}
			}
			else
			{
				foreach (var i in indexesToBuild)
				{
					logger.LogDebug($" - Building step {goal.GoalSteps[i].Text.MaxLength(20)} - {stopwatch.ElapsedMilliseconds}");
					var buildStepError = await BuildStep(goal, i);
					logger.LogDebug($" - Done building step {goal.GoalSteps[i].Text.MaxLength(20)} - {stopwatch.ElapsedMilliseconds}");
					if (buildStepError != null)
					{
						failedIndexes.Add(i);
						if (!buildStepError.ContinueBuild) return buildStepError;
						groupedBuildErrors.Add(buildStepError);
					}
				}
			}

			// Reads the answer the prefetch above already has, and only asks for itself when it has
			// none: a goal whose steps were all already built, or a prefetch that did not run. It is
			// asked after the steps, which do not read it, so a request that fails for every step (a
			// missing llm key) fails on a step first, where the app's `on step error` builder event
			// gets it.
			(goal, var error) = await CreateDescriptionForGoal(goal, oldGoal);
			if (error != null)
			{
				var result = await eventRuntime.RunGoalErrorEvents(goal, 0, error, true);
				if (result.Error != null) return new GoalBuilderError(result.Error, goal, ContinueBuild: false);

				return await BuildGoal(container, goal, context, errorCount, goalIndex);
			}

			logger.LogDebug($" - Cleanup and injections - {stopwatch.ElapsedMilliseconds}");
			RemoveUnusedPrFiles(goal);
			RegisterForPLangUserInjections(container, goal);

			logger.LogDebug($" - Done with cleanup, running build events - {stopwatch.ElapsedMilliseconds}");

			(vars, buildEventError) = await eventRuntime.RunBuildGoalEvents(EventType.After, goal);
			if (!ContinueBuildGoal(buildEventError, goal))
			{
				return buildEventError;
			}

			AlignBuiltStepsWithPrFiles(goal, indexesToBuild);
			ReportBuiltSteps(goal, indexesToBuild.Where(i => !moved.Contains(i) && !failedIndexes.Contains(i)), stepsBuildStart);
			WriteToGoalPrFile(goal);
			logger.LogInformation($"Done building all goals {goal.GoalName} - It took {stopwatch.ElapsedMilliseconds}ms");
			deciderReport.RecordGoalBuilt(goal, stopwatch.Elapsed);

			return (groupedBuildErrors.Count > 0) ? groupedBuildErrors : null;
		}

		// --rebuild=<goal file>:<line> builds that one step again, asking the llm instead of reading its cache. Every
		// other step and goal builds as it would without it. The steps are found by ResolveRebuildSteps.
		private static HashSet<string> RebuildSteps => AppContext.GetData(RebuildStepsKey) as HashSet<string> ?? EmptySteps;
		private static readonly HashSet<string> EmptySteps = new();
		private const string RebuildStepsKey = "rebuildsteps";
		private static string StepKey(string absoluteGoalPath, int lineNumber) => absoluteGoalPath.ToLowerInvariant() + ":" + lineNumber;

		/// <summary>Whether a step of this goal is to be built again.</summary>
		public static bool ShouldRebuild(Goal goal)
		{
			if (RebuildSteps.Count == 0) return false;
			return goal.GoalSteps.Any(ShouldRebuild);
		}

		/// <summary>Whether this step is to be built again.</summary>
		public static bool ShouldRebuild(GoalStep step)
		{
			if (RebuildSteps.Count == 0 || step.Goal == null) return false;
			return RebuildSteps.Contains(StepKey(step.Goal.AbsoluteGoalPath, step.LineNumber));
		}

		/// <summary>
		/// Finds the step each `--rebuild=<goal file>:<line>` names. The line is the step's first line, as in an error
		/// (`/Start.goal:12`), or a line the step continues on. The goal file is relative to the app, as with --goal.
		/// </summary>
		public static IBuilderError? ResolveRebuildSteps(IReadOnlyList<string> targets, IEnumerable<Goal> goals, IPLangFileSystem fileSystem)
		{
			var steps = new HashSet<string>();
			foreach (var target in targets)
			{
				var colon = target.LastIndexOf(':');
				if (string.IsNullOrWhiteSpace(target) || colon <= 0 || !int.TryParse(target.Substring(colon + 1), out int line) || line < 1)
				{
					return new BuilderError($"--rebuild{(target.Length > 0 ? "=" + target : "")} does not name a step. Write --rebuild=<goal file>:<line>, e.g. --rebuild=Start.goal:12, the line as in an error message.",
						Key: "RebuildNeedsStep", StatusCode: 400, ContinueBuild: false);
				}

				var relative = target.Substring(0, colon).Trim().Trim('"').Replace('\\', '/').TrimStart('/');
				var goalsInFile = goals.Where(g => g.RelativeGoalPath.Replace('\\', '/').TrimStart('/').Equals(relative, StringComparison.OrdinalIgnoreCase)).ToList();
				if (goalsInFile.Count == 0)
				{
					return new BuilderError($"--rebuild={target}: there is no goal file {relative} in this app.", Key: "RebuildGoalFileNotFound", StatusCode: 404, ContinueBuild: false);
				}

				var lines = fileSystem.File.ReadAllLines(goalsInFile[0].AbsoluteGoalPath);
				var stepLine = StepLineAt(lines, line);
				var step = stepLine == null ? null : goalsInFile.SelectMany(g => g.GoalSteps).FirstOrDefault(s => s.LineNumber == stepLine);
				if (step == null)
				{
					var text = line <= lines.Length ? lines[line - 1].Trim() : "";
					return new BuilderError($"--rebuild={target}: line {line} of {relative} is not a step{(text.Length > 0 ? $" ({text.MaxLength(60)})" : line > lines.Length ? $", the file has {lines.Length} lines" : ", it is empty")}. Give the line of a step, as in an error message.",
						Key: "RebuildLineIsNotAStep", StatusCode: 400, ContinueBuild: false);
				}
				steps.Add(StepKey(goalsInFile[0].AbsoluteGoalPath, step.LineNumber));
			}
			AppContext.SetData(RebuildStepsKey, steps);
			return null;
		}

		/// <summary>
		/// A `run File.cs` step whose .cs has changed, or whose .dll is missing, is built again, as if --rebuild named it:
		/// the goal file has not changed, but what the step runs has. keep: the steps --rebuild named stay.
		/// </summary>
		public static void RebuildStepsOfChangedCsFiles(IEnumerable<Goal> goals, IPLangFileSystem fileSystem, bool keep)
		{
			var steps = keep ? new HashSet<string>(RebuildSteps) : new HashSet<string>();
			foreach (var step in goals.SelectMany(g => g.GoalSteps))
			{
				if (step.Goal == null || BuildDryRun.ChangedCSharpFile(fileSystem, step.Goal, step) is not { Path: { } source }) continue;

				steps.Add(StepKey(step.Goal.AbsoluteGoalPath, step.LineNumber));
				// The step's build compiles a .dll that is older than its .cs. A changed .cs may be older than the .dll
				// (checked out, copied), so the .dll is dated before it; it stays, should the build fail.
				var dll = source.Replace(".cs", ".dll");
				if (fileSystem.File.Exists(dll)) fileSystem.File.SetLastWriteTimeUtc(dll, fileSystem.File.GetLastWriteTimeUtc(source).AddSeconds(-1));
			}
			AppContext.SetData(RebuildStepsKey, steps);
		}

		// The first line of the step that line (1 based) is part of: the line itself when it starts a step (`- ...`), the
		// step above it when it is an indented line the step continues on. Null for a comment, an empty line or a goal name.
		private static int? StepLineAt(string[] lines, int line)
		{
			if (line > lines.Length) return null;
			for (int i = line - 1; i >= 0; i--)
			{
				var text = lines[i];
				var trimmed = text.TrimStart();
				if (trimmed.StartsWith("-")) return i + 1;
				if (string.IsNullOrWhiteSpace(text) || trimmed.StartsWith("/") || !(text.StartsWith(" ") || text.StartsWith("\t"))) return null;
			}
			return null;
		}

		private async Task<(bool IsBuilt, IBuilderError? Error)> GoalIsBuilt(Goal goal, GroupedBuildErrors? validationError, IEngine engine, PLangContext context)
		{
			// A goal with a step named by --rebuild is not built yet, whatever the hashes say: this returns before the
			// step loop, which builds that step again and finds the others built.
			if (ShouldRebuild(goal)) return (false, null);

			if (validationError == null) return (!goal.HasChanged, null);

			var missingSettings = validationError.ErrorChain.Where(p => p.Exception?.GetType() == typeof(MissingSettingsException));
			if (!missingSettings.Any())
			{
				if (validationError != null)
				{
					validationError.Step.IsValid = false;
					return (false, null);
				}
				return (goal.HasChanged, null);
			}

			var error = await MissingSettingsHelper.Handle(engine, context, missingSettings);
			if (error != null)
			{
				var me = new MultipleBuildError(validationError);
				me.Add(error);
				return (false, me);
			}

			return (!goal.HasChanged, null);

		}

		private async Task<IBuilderError?> BuildStep(Goal goal, int i, List<string>? excludeModules = null)
		{
			if (excludeModules == null) excludeModules = new();

			var buildStepError = await stepBuilder.BuildStep(goal, i, excludeModules);
			if (buildStepError != null)
			{
				buildStepError = await ContinueBuildStep(buildStepError, goal, i, excludeModules);
				if (buildStepError != null)
				{
					return buildStepError;
				}
			}
			goal.GoalSteps[i].Hash = null;
			goal.GoalSteps[i].Hash = JsonConvert.SerializeObject(goal.GoalSteps[i], GoalSerializer.Settings).ComputeHash().Hash;
			WriteToGoalPrFile(goal);

			return null;
		}

		private bool ContinueBuildGoal(IBuilderError? buildStepError, Goal goal)
		{
			if (buildStepError == null) return true;

			if (buildStepError.Goal == null) buildStepError.Goal = goal;

			AddToBuildErrors(buildStepError);
			

			return buildStepError.ContinueBuild;
		}

		private readonly object buildErrorsLock = new();
		// One event driven rebuild per step per build, so an event that keeps saying retry on a
		// cause it did not fix cannot loop.
		private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> eventRetries = new();
		private static readonly HashSet<string> fixedCauses = new();

		public void AddToBuildErrors(IBuilderError buildStepError)
		{
			lock (buildErrorsLock)
			{
			// One error per step: the same error, or another one for the same step, is not added twice.
			bool known = BuildErrors.Any(p => p == buildStepError
				|| (buildStepError.Step != null && p.Step != null
					&& p.Step.RelativeGoalPath == buildStepError.Step.RelativeGoalPath
					&& p.Step.LineNumber == buildStepError.Step.LineNumber));
			if (!known)
			{
				BuildErrors.Add(buildStepError);

				logger.LogWarning($"  - ❌ Error building goal - {buildStepError.MessageOrDetail}");
			}
			}
		}

		private async Task<IBuilderError?> ContinueBuildStep(IBuilderError? buildStepError, Goal goal, int stepIndex, List<string> excludeModules)
		{
			if (buildStepError == null) return null;

			if (buildStepError.Goal == null) buildStepError.Goal = goal;
			if (buildStepError.Step == null) buildStepError.Step = goal.GoalSteps[stepIndex];

			if (buildStepError is IInvalidModuleError ime && excludeModules.Count < 3)
			{
				logger.LogWarning($"  - ❌ Error building step - Error Message: {buildStepError.MessageOrDetail}");

				excludeModules.Add(ime.ModuleType);
				logger.LogWarning($"  - 🔍 Will try to find another module - attempt {excludeModules.Count + 1} of 3");

				var result = await BuildStep(goal, stepIndex, excludeModules);
				return result;
			}
			else if (excludeModules.Count > 0)
			{
				logger.LogError($"  - ❌ Error finding module for step. I tried '{string.Join("', '", excludeModules)}' - Error message: {buildStepError.MessageOrDetail}");
			}

			// The builder has step error events of its own, system/events/BuilderEvents.goal, written
			// in plang like the runtime ones. Until here they were never asked about a step that
			// failed to build. An event that fixes the cause, building the Setup goal a datasource
			// comes from say, ends with retry, and the step builds again with the cause gone.
			var step = goal.GoalSteps[stepIndex];
			step.Retry = false;
			// Steps build in parallel, so two of them fail on the same cause at the same time. The
			// events run one at a time, and a cause an event has fixed once is fixed for every
			// step: the next step with the same cause is built again without running the event,
			// which for a datasource meant building its Setup goal a second time on top of the
			// first, with the first still in use.
			var cause = buildStepError.Key + ":" + string.Join(",", (buildStepError as Error)?.Properties?.Values.Select(v => v?.ToString()) ?? []);
			(object? Variables, IError? Error) handled = (null, buildStepError);
			await BuilderGoals.OneAtATime(async () =>
			{
				if (fixedCauses.Contains(cause))
				{
					step.Retry = true;
				}
				else
				{
					handled = await eventRuntime.RunOnErrorStepEvents(buildStepError, goal, step, isBuilder: true);
					// `retry` keeps its request in the run's state (GoalRuntimeState), on the step itself only outside a run.
					if (GoalRuntimeState.TakeRetry(step) | (buildStepError.Step != null && GoalRuntimeState.TakeRetry(buildStepError.Step))) step.Retry = true;
					if (step.Retry || buildStepError.Step?.Retry == true) fixedCauses.Add(cause);
				}
				return true;
			});
			var retryKey = goal.RelativeGoalPath + ":" + step.LineNumber;
			// The retry step marks the step the error carries, which is not always the same object as
			// the goal's. Both are read, and the count the retry step writes is reset so the .pr is
			// not left saying the step was retried; the builder keeps its own count.
			var errorStep = buildStepError.Step;
			var retry = step.Retry || errorStep?.Retry == true;
			step.Retry = false; step.RetryCount = 1;
			if (errorStep != null) { errorStep.Retry = false; errorStep.RetryCount = 1; }
			if (retry && eventRetries.AddOrUpdate(retryKey, 1, (_, n) => n + 1) == 1)
			{
				logger.LogWarning($"  - Build event handled '{buildStepError.Key}' for step {step.LineNumber}, building it again");
				return await BuildStep(goal, stepIndex, excludeModules);
			}
			step.Retry = false;
			if (handled.Error is IBuilderError replaced && replaced != buildStepError) buildStepError = replaced;

			AddToBuildErrors(buildStepError);

			return buildStepError;
		}

		private async Task<GroupedBuildErrors?> ValidateSteps(Goal goal, List<GoalStep> realigned)
		{
			// Since step has not been build we disable build validation for all
			// steps that come after as they can be affected by previous steps. 
			// example of that, steps that creates table but is not build,
			// step after that insert into table will fail
			if (goal.HasChanged && !goal.IsSetup) return null;

			Stopwatch stopwatch = Stopwatch.StartNew();
			GroupedBuildErrors errors = new();
			bool stepsNotBuilt = false;
			foreach (var step in goal.GoalSteps)
			{
				logger.LogDebug($"   - Validating step {step.Text.MaxLength(10)} - {stopwatch.ElapsedMilliseconds}");
				var functionResult = step.GetFunction(fileSystem);
				if (functionResult.Function == null)
				{
					stepsNotBuilt = true;
					step.IsValid = false;
					continue;
				}

				if (functionResult.Error != null)
				{
					step.ValidationErrors.Add(functionResult.Error);
					step.IsValid = false;
					step.Reload = true;
					errors.Add(functionResult.Error);

					// skip rest of validation, we already know this step has invalid build
					continue;
				}


				logger.LogDebug($"   - Found function, validating... - {stopwatch.ElapsedMilliseconds}");

				// A goal written by an earlier build can list another module than the step's .pr file;
				// the function is validated on the module it was built for.
				if (StepPrFiles.AlignModuleWithInstruction(step, step.Instruction, logger)) realigned.Add(step);

				(var parameterProperties, var returnObjectsProperties, var invalidFunctionError) = methodHelper.ValidateFunctions(step, null);
				if (invalidFunctionError != null)
				{
					step.ValidationErrors.Add(invalidFunctionError);
					step.Reload = true;
					step.IsValid = false;
					errors.Add(invalidFunctionError);

					// skip rest of validation, we already know this step has invalid build
					continue;
				}

				// all steps need to be build before running step validation
				if (!stepsNotBuilt)
				{
					logger.LogDebug($"   - Validated function, run builder methods - {stopwatch.ElapsedMilliseconds}");

					var builderRun = await instructionBuilder.RunStepValidation(step, step.Instruction, functionResult.Function);
					if (builderRun.Error != null)
					{
						builderRun.Error.Step = step;
						builderRun.Error.Goal = goal;

						step.ValidationErrors.Add(builderRun.Error);
						errors.Add(builderRun.Error);
						step.Reload = true;
						step.IsValid = false;

						// skip rest of validation, we already know this step has invalid build
						continue;
					}

					logger.LogDebug($"   - Done running builder methods - {stopwatch.ElapsedMilliseconds}");
				}

				if (string.IsNullOrEmpty(step.Hash))
				{
					step.IsValid = false;
					step.Reload = false;
					continue;
				}
				step.IsValid = true;

			}

			goal.IsValid = !goal.GoalSteps.Any(p => !p.IsValid);
			

			return (errors.Count > 0) ? errors : null;
		}


		private void RegisterForPLangUserInjections(IServiceContainer container, Goal goal)
		{
			foreach (var injection in goal.Injections)
			{

				RegisterForPLangUserInjections(container, injection.Type, injection.Path, injection.IsGlobal, injection.EnvironmentVariable, injection.EnvironmentVariableValue);

			}
		}

		private IBuilderError LoadInjections(Goal goal)
		{
			goal.Injections.RemoveAll(p => !p.AtSignInjection);

			var injectionSteps = goal.GoalSteps.Where(p => p.ModuleType == "PLang.Modules.InjectModule");
			foreach (var injection in injectionSteps)
			{
				var instruction = prParser.ParseInstructionFile(injection);
				if (instruction == null) continue;

				var gf = instruction.Function;

				var typeParam = gf.Parameters.FirstOrDefault(p => p.Name == "type");
				var pathToDllParam = gf.Parameters.FirstOrDefault(p => p.Name == "pathToDll");
				var isGlobalParam = gf.Parameters.FirstOrDefault(p => p.Name == "isDefaultOrGlobalForWholeApp");
				var environmentVariableParam = gf.Parameters.FirstOrDefault(p => p.Name == "environmentVariable");
				var environmentVariableValueParam = gf.Parameters.FirstOrDefault(p => p.Name == "environmentVariableValue");

				string type = (typeParam == null) ? null : (string)typeParam.Value;
				string pathToDll = (pathToDllParam == null) ? null : (string)pathToDllParam.Value;
				bool isGlobal = (isGlobalParam == null) ? false : (bool)isGlobalParam.Value;
				string? environmentVariable = (environmentVariableParam == null) ? null : (string?)environmentVariableParam.Value;
				string environmentVariableValue = (environmentVariableValueParam == null) ? null : (string?)environmentVariableValueParam.Value;

				var dependancyInjection = new Injections(type, pathToDll, isGlobal, environmentVariable, environmentVariableValue);

				goal.Injections.Add(dependancyInjection);


			}
			return null;


		}

		private void RegisterForPLangUserInjections(IServiceContainer container, string type, string path, bool isGlobal, string? environmentVariable = null, string? environmentVariableValue = null)
		{
			container.RegisterForPLangUserInjections(type, path, isGlobal, environmentVariable, environmentVariableValue);
		}

		// A step that was built in an earlier attempt and then failed in a later one, with another module,
		// is left listing the module of the failed attempt while its .pr file still holds the earlier,
		// complete build. Before the goal is written each built step is checked against its .pr file and
		// the instruction wins, so 00. Goal.pr never lists a module the step's function is not on.
		// The step text does not prove what a step does, its .pr does. One line per step built in this
		// build names the module and method it became, so a wrong mapping shows without opening the .pr.
		// A step that was already built also passes through BuildStep, so only a .pr written since
		// builtSince counts.
		private void ReportBuiltSteps(Goal goal, IEnumerable<int> stepIndexes, DateTime builtSince)
		{
			var goalPath = goal.RelativeGoalPath.TrimStart('/', '\\');
			foreach (var i in stepIndexes)
			{
				var step = goal.GoalSteps[i];
				if (string.IsNullOrEmpty(step.AbsolutePrFilePath) || !fileSystem.File.Exists(step.AbsolutePrFilePath)) continue;
				if (fileSystem.File.GetLastWriteTimeUtc(step.AbsolutePrFilePath) < builtSince) continue;

				var (instruction, error) = InstructionCreator.Create(step.AbsolutePrFilePath, fileSystem);
				if (error != null || instruction?.Function == null) continue;

				var module = (instruction.ModuleType ?? step.ModuleType ?? "").Replace("PLang.Modules.", "");
				logger.LogInformation($"{goalPath}:{step.LineNumber} → {module}.{instruction.Function.Name}");
			}
		}

		private void AlignBuiltStepsWithPrFiles(Goal goal, IEnumerable<int> stepIndexes)
		{
			foreach (var i in stepIndexes)
			{
				var step = goal.GoalSteps[i];
				if (string.IsNullOrEmpty(step.AbsolutePrFilePath) || !fileSystem.File.Exists(step.AbsolutePrFilePath)) continue;

				var (instruction, error) = InstructionCreator.Create(step.AbsolutePrFilePath, fileSystem);
				if (error != null) continue;
				if (!StepPrFiles.AlignModuleWithInstruction(step, instruction, logger)) continue;

				step.Hash = null;
				step.Hash = JsonConvert.SerializeObject(step, GoalSerializer.Settings).ComputeHash().Hash;
			}
		}

		// With --buildparallel every step that finishes writes the goal, from its own task. Unlocked, a write
		// serialized before another step was done could land after that step's own write and put the
		// earlier state back, and two writes could run over each other in the same file.
		private IBuilderError? WriteToGoalPrFile(Goal goal)
		{
			lock (goal)
			{
				if (!fileSystem.Directory.Exists(goal.AbsolutePrFolderPath))
				{
					fileSystem.Directory.CreateDirectory(goal.AbsolutePrFolderPath);
				}

				var error = LoadInjections(goal);
				if (error != null) return error;

				goal.BuilderVersion = PlangHelper.GetVersion();
				goal.Hash = "";

				var json = JsonConvert.SerializeObject(goal, GoalSerializer.Settings);
				goal.Hash = json.ComputeHash().Hash;

				json = JsonConvert.SerializeObject(goal, GoalSerializer.Settings);
				fileSystem.File.WriteAllText(goal.AbsolutePrFilePath, json);
				return null;
			}
		}

		private async Task<(Goal, IBuilderError?)> LoadMethodAndDescription(Goal goal)
		{
			Goal? oldGoal = JsonHelper.ParseFilePath<Goal>(fileSystem, goal.AbsolutePrFilePath);
			if (oldGoal != null)
			{
				goal.GoalInfo = oldGoal.GoalInfo;
			}


			return await CreateDescriptionForGoal(goal, oldGoal);

		}

		public record GoalDescription(string Description, Dictionary<string, string>? IncomingVariablesRequired = null);

		// The comment above a goal is the author's own first sentence of its description. It goes in front
		// word for word, and any copy of it the model wrote into the details is taken out.
		public static string WithAuthorComment(Goal goal, string description)
		{
			var comment = goal.Comment?.Trim();
			if (string.IsNullOrEmpty(comment)) return description;

			var details = description.Replace("/ " + comment, "").Replace(comment, "").Trim();
			return details.Length == 0 ? comment : comment + " " + details;
		}

		private async Task<(Goal, IBuilderError?)> CreateDescriptionForGoal(Goal goal, Goal? oldGoal)
		{

			// PLangRedescribe=1 writes the description again for goals whose text has not changed, for when
			// the way descriptions are written changes. Without it a description is only made when the goal changes.
			var redescribe = Environment.GetEnvironmentVariable("PLangRedescribe") == "1";
			if (!redescribe && !string.IsNullOrEmpty(goal.Description) && goal.GetGoalAsString() == oldGoal?.GetGoalAsString())
			{
				return (goal, null);
			}

			// Usually answered already, beside the step properties, in one request for the goal.
			var batched = deciderCache.ForGoal(goal).Description(goal.GetGoalAsString());
			if (batched != null)
			{
				goal.Description = WithAuthorComment(goal, batched.Value.Description);
				goal.IncomingVariablesRequired = batched.Value.Incoming;
				return (goal, null);
			}

			logger.LogDebug($" - Create desription for goal {goal.GoalName}");

			var promptMessage = new List<LlmMessage>();
			promptMessage.Add(new LlmMessage("system", $@"
You will receive a code written in Plang programming language
Your job is to write a description for this Goal called {goal.GoalName} and find out what variables are needed for the execution of the code.

The description is written for the person or program that calls this goal, not for the programmer who maintains it.
The FIRST sentence says what the caller gets or what changes for them, in plain terms of the business, for example ""Marks all unhandled incoming mail of a company as handled."" It never says how the goal does it: no files, SQL, variables, templates or step order in that sentence.
When the goal starts with a comment (a line starting with /), that comment is the author's own first sentence and is put in front of your text for you: write only the details that come after it, and never repeat it or put a slash in front of anything.

Use the comments and steps to build the description,
Goal works like a function for programming language Plang. 
Goal defines 1 or more steps. 
Comments start with /
Steps start with dash(-). 
%Variable% is defined with starting and ending %.
When writing %variable% in description, escape the variable with \, e.g. \%variable\%
Analyze the goal and list out variables that are required to be sent to this goal to make it work, key is name of variable, value is description and write to IncomingVariablesRequired
Step that writes into a variable are creating that variable
Describe conditions that are affected by variables, describe what value of variable should be to call goal or perform some steps
[llm] or step starting with system: and contains scheme:, will create variables from that scheme automatically, e.g. scheme: {{ name:string }} will create %name% variable
Be concise
"));
			Type responseType = typeof(GoalDescription);
			string model = "gpt-4o-mini";
			promptMessage.Add(new LlmMessage("user", goal.GetGoalAsString()));
			var llmRequest = new LlmRequest("GoalDescription", promptMessage, model);
			llmRequest.Goal = goal;
			llmRequest.Step = goal.GoalSteps.FirstOrDefault();

			(var result, var queryError) = await llmServiceFactory.CreateHandler().Query(llmRequest, responseType);
			if (queryError is IBuilderError builderError) return (goal, builderError);
			if (queryError != null) return (goal, new GoalBuilderError(queryError, goal, false));

			var goalDescription = result as GoalDescription;
			if (goalDescription == null)
			{
				return (goal, new GoalBuilderError("Could not create description for goal", goal));
			}

			goal.Description = WithAuthorComment(goal, goalDescription.Description);
			goal.IncomingVariablesRequired = goalDescription.IncomingVariablesRequired;
			logger.LogDebug($" - Done creating desription for goal {goal.GoalName}");
			return (goal, null);
		}

		/*
		public async Task<(DataSource? DataSource, IError? Error)> GetOrCreateDataSource(string? name)
		{

			if (string.IsNullOrEmpty(name))
			{
				return await dbSettings.GetDefaultDataSource();
			}

			var dataSourceResult = await dbSettings.GetDataSource(name);
			if (dataSourceResult.DataSource != null) return dataSourceResult;

			return await dbSettings.CreateDataSource(name);
		}*/

		// A setup goal is an event source: a step that has run is recorded in SetupRunOnce and never
		// runs again, so the only safe change is a new step at the end. A step that was rewritten,
		// inserted before built steps or removed builds fine but never reaches an existing database,
		// or runs out of order. It is a warning, not an error: while an app is being written the
		// steps may be rewritten when SetupRunOnce is cleared with them.
		private void WarnOnRewrittenSetupSteps(Goal goal, Goal oldGoal)
		{
			var oldSteps = oldGoal.GoalSteps;
			var newSteps = goal.GoalSteps;
			var oldTexts = new HashSet<string>(oldSteps.Select(p => p.Text));
			var newTexts = new HashSet<string>(newSteps.Select(p => p.Text));
			var goalPath = goal.RelativeGoalPath.TrimStart('/', '\\');
			const string advice = "is an event source: leave the steps that were built as they were and append a new step that makes the change (see SetupAndMigrations.md).";

			var removedIndexes = Enumerable.Range(0, oldSteps.Count).Where(i => !newTexts.Contains(oldSteps[i].Text)).ToList();
			for (int i = 0; i < newSteps.Count; i++)
			{
				if (oldTexts.Contains(newSteps[i].Text)) continue;

				if (removedIndexes.Remove(i))
				{
					logger.LogWarning($"{goalPath}:{newSteps[i].LineNumber} changed a step that was built before. {goalPath} {advice}");
				}
				else if (newSteps.Skip(i + 1).Any(p => oldTexts.Contains(p.Text)))
				{
					logger.LogWarning($"{goalPath}:{newSteps[i].LineNumber} is a new step before steps that were built before. {goalPath} {advice}");
				}
			}
			foreach (var i in removedIndexes)
			{
				logger.LogWarning($"{goalPath}: the step '{oldSteps[i].Text.MaxLength(60)}' (line {oldSteps[i].LineNumber}) was built before and is gone. {goalPath} {advice}");
			}
		}

		private void RemoveUnusedPrFiles(Goal goal)
		{
			if (!fileSystem.Directory.Exists(goal.AbsolutePrFolderPath)) return;
			var files = fileSystem.Directory.GetFiles(goal.AbsolutePrFolderPath, "*.pr");
			foreach (var file in files)
			{
				string fileNameInGoalFolder = Path.GetFileName(file);
				if (fileNameInGoalFolder.StartsWith(ISettings.GoalFileName)) continue;

				if (goal.GoalSteps.FirstOrDefault(p => p.PrFileName == fileNameInGoalFolder) == null)
				{
					fileSystem.File.Delete(file);
				}
			}

			var dirs = fileSystem.Directory.GetDirectories(goal.AbsolutePrFolderPath).Select(p =>
					p.WithoutRoot(goal.AbsoluteAppStartupFolderPath)
					.TrimStart(fileSystem.Path.DirectorySeparatorChar)).ToList();

			foreach (var subGoal in goal.SubGoals)
			{
				dirs.Remove(fileSystem.Path.GetDirectoryName(subGoal) ?? "");
			}

			foreach (var dir in dirs)
			{
				fileSystem.Directory.Delete(dir, true);
			}
			int i = 0;

		}
		private bool GoalNameContainsMethod(Goal goal)
		{
			var goalName = goal.GoalName.ToUpper() + " " + goal.Comment;
			var match = Regex.Match(goalName, @"\s+(GET|POST|DELETE|PATCH|OPTION|HEAD|PUT)($|.*)");
			return match.Success;
		}

	}

}
