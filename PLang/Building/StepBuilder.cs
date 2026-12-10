using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PLang.Attributes;
using PLang.Building.Model;
using PLang.Building.Parsers;
using PLang.Errors;
using PLang.Errors.Builder;
using PLang.Errors.Handlers;
using PLang.Events;
using PLang.Events.Types;
using PLang.Exceptions;
using PLang.Exceptions.AskUser;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.Services.CompilerService;
using PLang.Services.LlmService;
using PLang.Utils;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using static PLang.Modules.BaseBuilder;

namespace PLang.Building;

public interface IStepBuilder
{
	Task<IBuilderError?> BuildStep(Goal goal, int stepNr, List<string>? excludeModules = null, IBuilderError? invalidFunctionError = null);

	// Asks the decider which module every step about to be built uses, in one request, before any
	// of them are built. Answers land in the cache and BuildStep reads them instead of asking.
	Task PrefetchModules(Goal goal, IReadOnlyList<int> stepIndexes);

	// With the modules and methods decided, one llm request fills the parameters of every step.
	Task PrefetchInstructions(Goal goal, IReadOnlyList<int> stepIndexes);
}

public class StepBuilder : IStepBuilder
{
	private readonly IPLangFileSystem fileSystem;
	private readonly ILlmServiceFactory llmServiceFactory;
	private readonly Lazy<ILogger> logger;
	private readonly IInstructionBuilder instructionBuilder;
	private readonly IEventRuntime eventRuntime;
	private readonly ITypeHelper typeHelper;
	private readonly MemoryStack memoryStack;
	private readonly VariableHelper variableHelper;
	private readonly IErrorHandlerFactory exceptionHandlerFactory;
	private readonly PLangAppContext appContext;
	private readonly PLangContext context;
	private readonly ISettings settings;
	private readonly IEngine engine;
	private readonly PrParser prParser;
	private readonly IGoalParser goalParser;
	private readonly IBuilderDecider decider;
	private readonly IBuilderDeciderCache deciderCache;
	private readonly IBuilderDeciderReport deciderReport;
	private readonly IBatchedInstructionBuilder batchedInstructionBuilder;

	private const double DeciderConfidenceThreshold = BuilderDecider.ConfidenceThreshold;
	private IMemoryStackAccessor memoryStackAccessor;

	public StepBuilder(Lazy<ILogger> logger, IPLangFileSystem fileSystem, ILlmServiceFactory llmServiceFactory,
				IInstructionBuilder instructionBuilder, IEventRuntime eventRuntime, ITypeHelper typeHelper,
				IMemoryStackAccessor memoryStackAccessor, VariableHelper variableHelper, IErrorHandlerFactory exceptionHandlerFactory,
				PLangAppContext appContext, IPLangContextAccessor contextAccessor, ISettings settings, IEngine engine,
				PrParser prParser, IGoalParser goalParser, IBuilderDecider decider, IBuilderDeciderCache deciderCache, IBuilderDeciderReport deciderReport,
				IBatchedInstructionBuilder batchedInstructionBuilder)
	{
		this.batchedInstructionBuilder = batchedInstructionBuilder;
		this.decider = decider;
		this.deciderCache = deciderCache;
		this.deciderReport = deciderReport;
		this.fileSystem = fileSystem;
		this.llmServiceFactory = llmServiceFactory;
		this.logger = logger;
		this.instructionBuilder = instructionBuilder;
		this.eventRuntime = eventRuntime;
		this.typeHelper = typeHelper;
		this.memoryStack = memoryStackAccessor.Current;
		this.variableHelper = variableHelper;
		this.exceptionHandlerFactory = exceptionHandlerFactory;
		this.appContext = appContext;
		this.context = contextAccessor.Current;
		this.settings = settings;
		this.engine = engine;
		this.prParser = prParser;
		this.goalParser = goalParser;
		this.memoryStackAccessor = memoryStackAccessor;
	}

	public async Task<IBuilderError?> BuildStep(Goal goal, int stepIndex, List<string> excludeModules, IBuilderError? previousBuildError = null)
	{
		var step = (stepIndex < goal.GoalSteps.Count) ? goal.GoalSteps[stepIndex] : null;
		if (step == null)
		{
			return new GoalBuilderError($"Step nr. {stepIndex + 1} could not be loaded from goal {goal.GoalName}. This is unusual behaviour and should not happen. Try deleting the .pr file from {goal.AbsolutePrFolderPath}.", goal);
		}
		if (previousBuildError?.ErrorChain.Count > 3)
		{
			return new StepBuilderError($"Could not get answer from LLM. Will NOT try again. Tried {previousBuildError?.ErrorChain.Count} times. Will continue to build next step.", step);
		}

		try
		{
			// check if step has been build to speed up the build process
			var hasBeenBuild = await StepHasBeenBuild(step, stepIndex, excludeModules);
			if (hasBeenBuild.Error != null && hasBeenBuild.Error.Key != "InvalidInstructionFile") return hasBeenBuild.Error;
			if (hasBeenBuild.IsBuilt) return null;

			var (vars, error) = await BuilderGoals.OneAtATime(() => eventRuntime.RunBuildStepEvents(EventType.Before, goal, step, stepIndex));
			if (error != null) return error;

			// build info about step, name, description and module type
			(step, error) = await BuildStepInformationWithRetry(goal, step, stepIndex, excludeModules, previousBuildError);
			if (error != null) return error;

			// builds the instruction set to execute
			(var instruction, error) = await BuildInstruction(this, goal, step);
			if (error != null) return error;

			// builds properties on the step, caching, errorhandling, logger
			(step, error) = await BuildStepProperties(goal, step, instruction);
			if (error != null) return error;

			logger.Value.LogInformation(StepSummary.Describe(step, instruction!));

			if (step.Confidence != null && step.Confidence < DeciderConfidenceThreshold)
			{
				logger.Value.LogWarning($"{step.Confidence:0.00} confidence");
			}

			if (!string.IsNullOrEmpty(step.Inconsistency))
			{
				logger.Value.LogWarning($"  - ⚠️  Inconsistency: {step.Inconsistency}");
			}
			//CheckForBuildRunner(goal, step, instruction);

			//Set reload to false after Build Instruction
			step.Reload = false;
			step.Generated = DateTime.Now;
			step.RelativeGoalPath = goal.RelativeGoalPath;

			var result = await BuilderGoals.OneAtATime(() => eventRuntime.RunBuildStepEvents(EventType.After, goal, step, stepIndex));
			return result.Error;
		}
		catch (Exception ex)
		{
			IBuilderError error;
			if (ex.InnerException is PLang.Errors.Handlers.AskUserError)
			{
				ex = ex.InnerException;
			}

			if (ex is PLang.Errors.Handlers.AskUserError mse)
			{
				return await HandleAskUser(mse, goal, stepIndex, excludeModules);

			}
			else
			{
				error = new ExceptionError(ex, Message: ex.Message, Step: step, Goal: goal);
			}
			(var isHandled, var handlerError) = await exceptionHandlerFactory.CreateHandler().Handle(error);
			if (isHandled)
			{
				return await BuildStep(goal, stepIndex, excludeModules);
			}
			else
			{
				if (handlerError == null || handlerError == error) return error;

				return ErrorHelper.GetMultipleBuildError(error, handlerError);
			}
		}

	}

	private async Task<(Model.Instruction? Instruction, IBuilderError? Error)> BuildInstruction(StepBuilder stepBuilder, Goal goal, GoalStep step, IBuilderError? previousBuilderError = null)
	{
		(var instruction, var error) = await instructionBuilder.BuildInstruction(this, goal, step, previousBuilderError);
		if (error == null) return (instruction, null);

		error.Step = step;
		error.Goal = goal;

		if (previousBuilderError != null) error.ErrorChain.Add(previousBuilderError);

		if (ShouldReturnError(step, error)) return (instruction, error);

		logger.Value.LogWarning("Error getting instruction, will try again. Error:" + error.Message);

		return await BuildInstruction(stepBuilder, goal, step, error);

	}

	private bool ShouldReturnError(GoalStep step, IBuilderError error)
	{
		var result = (error.ErrorChain.Count > 2 || !error.Retry || !error.ContinueBuild || error is IInvalidModuleError);
		if (result) return result;

		return error.RetryCount < GetErrorCount(step, error);
	}

	private async Task<IBuilderError?> HandleAskUser(AskUserError mse, Goal goal, int stepIndex, List<string> excludeModules)
	{
		// A missing setting is asked like every other one; when it gets no value it is the step's error, with key
		// MissingSetting, so the app's `on step error` builder event can set it and retry.
		if (mse is MissingSettingsException missingSetting)
		{
			var settingError = await BuilderGoals.OneAtATime(() => MissingSettingsHelper.HandleMissingSetting(engine, context, missingSetting));
			if (settingError != null)
			{
				return new StepBuilderError(settingError.Message, goal.GoalSteps[stepIndex], Key: settingError.Key, StatusCode: settingError.StatusCode, Retry: false)
				{
					Properties = (settingError as Error)?.Properties
				};
			}
			return await BuildStep(goal, stepIndex, excludeModules);
		}
		try
		{
			Console.WriteLine(mse.Message);
			var line = Console.ReadLine();

			var error = await mse.InvokeCallback(line);
			if (error != null && error is PLang.Errors.AskUser.AskUserError aue)
			{
				error = await HandleAskUserError(aue);
			}
			if (error != null)
			{
				return new BuilderError(error);
			}

			return await BuildStep(goal, stepIndex, excludeModules);
		}
		catch (AskUserError ex)
		{

			return await HandleAskUser(ex, goal, stepIndex, excludeModules);
		}
	}

	private async Task<IBuilderError?> HandleAskUserError(Errors.AskUser.AskUserError aue)
	{
		var (answer, error) = await BuilderGoals.OneAtATime(() => AskUser.GetAnswer(engine, context, aue.Message));
		if (error != null) return new BuilderError(error);

		(var isHandled, error) = await aue.InvokeCallback([answer]);
		if (error is AskUserError aueSecond)
		{
			return await HandleAskUserError(aue);
		}

		if (error is ExceptionError) return new BuilderError(error, false);
		if (error != null) return new BuilderError(error);
		return null;
	}

	private void CheckForBuildRunner(Goal goal, GoalStep step, Instruction instruction)
	{
		var program = typeHelper.GetRuntimeModules().FirstOrDefault(p => p.FullName == step.ModuleType + ".Program");
		if (program == null) return;

		var gf = instruction.Function as GenericFunction;
		if (gf == null) return;

		var methods = program.GetMethods().Where(p => p.Name == gf.Name);
		if (methods.Any()) return;
		/*
		var attribute = method.GetCustomAttribute(typeof(BuildRunner));
		if (attribute != null)
		{
			string goalFiles = "";
			//Engine.RunGoal(attribute.ToString(), goalFiles)
			int i = 0;
		}*/

	}

	private async Task<(bool IsBuilt, IBuilderError? Error)> StepHasBeenBuild(GoalStep step, int stepIndex, List<string> excludeModules)
	{
		// A step named by --rebuild is built again, so the .pr sitting next to it is not an answer.
		if (GoalBuilder.ShouldRebuild(step)) return (false, null);

		AppContext.TryGetSwitch(ReservedKeywords.StrictBuild, out bool isStrict);
		if (isStrict && step.Number != stepIndex) return (false, null);
		if (step.PrFileName == null || excludeModules.Count > 0) return (false, null);
		if (!step.PrFileName.StartsWith((stepIndex + 1).ToString().PadLeft(2, '0'))) return (false, null);

		if (!fileSystem.File.Exists(step.AbsolutePrFilePath))
		{
			return (false, null);
		}

		(var instruction, var error) = InstructionCreator.Create(step.AbsolutePrFilePath, fileSystem);
		if (error != null) return (false, new BuilderError(error));

		if (instruction!.Function == null || string.IsNullOrEmpty(instruction.Function.Name)) return (false, null);

		bool doReload = (step.Reload || instruction.Reload || step.Text != instruction.Text);
		step.Reload = doReload;
		if (step.Reload) return (!step.Reload, null);

		StepPrFiles.AlignModuleWithInstruction(step, instruction, logger.Value);
		if (IsConditionWithOtherModule(step, step.ModuleType)) return (false, null);
		if (IsRedirectWithWebCrawler(step, step.ModuleType)) return (false, null);

		var gf = instruction.Function;
		// lets load the return value into memoryStack
		if (gf.ReturnValues?.Count > 0)
		{
			await LoadVariablesIntoMemoryStack(gf, memoryStack, settings, step.ModuleType);
		}

		var builderRun = await this.instructionBuilder.RunStepValidation(step, instruction, gf);
		if (builderRun.Error != null) return (false, builderRun.Error);

		logger.Value.LogInformation($"{step.LineNumber}: Step {step.Name} is already built");
		return (true, null);
	}
	public Dictionary<string, List<IBuilderError>> ErrorCount { get; set; } = new();

	private async Task<(GoalStep, IBuilderError?)> BuildStepInformationWithRetry(Goal goal, GoalStep step, int stepIndex, List<string> excludeModules, IBuilderError? prevError = null)
	{
		if (step.ValidationErrors.Count > 0 && !string.IsNullOrEmpty(step.ModuleType))
		{
			logger.Value.LogInformation($"{step.LineNumber}: Using module {step.ModuleType} for {step.Text.Trim(['\n', '\r', '\t']).MaxLength(80)}");
			// since this is it contains validation error, no need to find out the module type
			// just go straight into fixing the method of the module
			return (step, null);
		}

		var result = await BuildStepInformation(goal, step, stepIndex, excludeModules, prevError);
		if (result.Error == null) return result;

		if (prevError != null) result.Error.ErrorChain.Add(prevError);
		if (ShouldReturnError(step, result.Error)) return (step, result.Error);

		logger.Value.LogWarning($"- Error building step, will try again. Error: {result.Error.Message}");

		return await BuildStepInformationWithRetry(goal, step, stepIndex, excludeModules, result.Error);
	}

	// One request for the whole goal instead of one per step. The state is every step of the goal,
	// including the ones that are not being rebuilt, because that context is what makes the answers
	// better: measured against asking step by step, the choices were identical on 37 of 37 steps
	// while 11 answers rose above the confidence threshold and 3 fell below it.
	public async Task PrefetchInstructions(Goal goal, IReadOnlyList<int> stepIndexes)
	{
		await batchedInstructionBuilder.PrefetchInstructions(goal, stepIndexes);
	}

	// --decider=mock reads each step's module and method out of the .pr sitting next to it instead
	// of asking the decision engine. It decides nothing, so it is no use for a real build: it is
	// there so the batched builder can be exercised and measured when the decision engine is
	// unavailable, which is the only part of the build it stands in for.
	private void SeedFromBuiltPrFiles(Goal goal, IReadOnlyList<int> stepIndexes, GoalDeciderAnswers cached)
	{
		foreach (var index in stepIndexes)
		{
			var step = goal.GoalSteps[index];
			if (string.IsNullOrEmpty(step.AbsolutePrFilePath) || !fileSystem.File.Exists(step.AbsolutePrFilePath)) continue;

			var (instruction, error) = InstructionCreator.Create(step.AbsolutePrFilePath, fileSystem);
			if (error != null || instruction?.Function == null || instruction.Text != step.Text) continue;

			var module = instruction.ModuleType ?? step.ModuleType;
			if (!string.IsNullOrEmpty(module)) cached.SetModule(step, new ModuleChoice(module, 1.0, new()));
			if (!string.IsNullOrEmpty(instruction.Function.Name)) cached.SetMethod(step, new MethodChoice(instruction.Function.Name, 1.0, new()));
		}
		logger.Value.LogWarning($"--decider=mock: read modules and methods for {cached.MethodCount} steps of {goal.GoalName} out of the built .pr files");
	}

	public async Task PrefetchModules(Goal goal, IReadOnlyList<int> stepIndexes)
	{
		if ((AppContext.GetData("decider") as string) == "mock")
		{
			if (goal.IsSystem || stepIndexes.Count == 0) return;
			var mocked = deciderCache.ForGoal(goal);
			mocked.Clear();
			SeedFromBuiltPrFiles(goal, stepIndexes, mocked);
			return;
		}
		if ((AppContext.GetData("decider") as string) == "off" || goal.IsSystem) return;
		// Worth doing even for a single changed step. It is the same one request, and the state is
		// the whole goal, so an edited step is decided knowing the steps around it, which is where
		// the accuracy came from: 11 answers rose above the threshold on that context alone.
		if (stepIndexes.Count == 0) return;

		// A goal built a second time, after a retry or after a running app edited it, must not read
		// the previous build's answers.
		var cached = deciderCache.ForGoal(goal);
		cached.Clear();

		var modules = typeHelper.GetModulesDictionary(null);

		// Every question in this phase offers the same 48 modules, and the api has no way to name a
		// criteria set once and point at it, so each copy of a description is paid for again. The
		// descriptions go in the state, which is shared, and the options are bare names. Measured on
		// 3 goals and 37 steps: 294 KB down to 93 KB, the same module chosen 37 out of 37 times.
		// Dropping the descriptions altogether is a different thing and is not safe: it answers
		// confidently and wrongly, picking the ui module for template steps.
		var catalogue = new StringBuilder("\n\nThese are the plang modules you may choose from:\n");
		var options = new Dictionary<string, string>();
		foreach (var module in modules)
		{
			catalogue.AppendLine($"- {module.Key}: {module.Value}");
			options[module.Key] = null!;
		}

		var questions = new Dictionary<string, DeciderQuestion>();
		foreach (var index in stepIndexes)
		{
			var step = goal.GoalSteps[index];
			// A module the developer named is not a decision, so it is not worth asking about.
			if (GetUserRequestedModule(step).Count == 1) continue;
			questions[QuestionKey(step)] = new DeciderQuestion(
				$"Step {step.Index + 1} of this goal is `{step.Text.Trim()}`. Which plang module implements what step {step.Index + 1} does?",
				options);
		}
		if (questions.Count == 0) return;

		var started354 = System.Diagnostics.Stopwatch.StartNew();
		Dictionary<string, DeciderAnswer>? answers;
		IError? error;
		try
		{
			(answers, error) = await decider.Choose(GoalState(goal) + catalogue, questions);
		}
		catch (MissingSettingsException)
		{
			// A missing decider key is the step's to handle: the first step built asks for it, and when nobody can answer it
			// is that step's MissingSetting error, which the app's `on step error` builder event gets.
			return;
		}
		deciderReport.RecordDeciderCall(goal, started354.Elapsed);
		if (error != null || answers == null)
		{
			// Nothing is lost: with an empty cache every step asks for itself, exactly as before.
			logger.Value.LogWarning($"Decider could not choose modules for {goal.GoalName} in one request, each step will ask on its own: {error?.Message}");
			return;
		}

		foreach (var index in stepIndexes)
		{
			var step = goal.GoalSteps[index];
			if (!answers.TryGetValue(QuestionKey(step), out var answer)) continue;
			cached.SetModule(step, new ModuleChoice(answer.Choice, answer.Confidence, answer.Probabilities));
		}
		logger.Value.LogDebug($"Decider chose modules for {cached.ModuleCount} steps of {goal.GoalName} in one request");

		await PrefetchMethods(goal, stepIndexes, cached);
	}

	// With the modules known, every step's method goes in a second request. Each question carries
	// its own module's method list, which is what makes one request possible at all: the options
	// are per question, only the state is shared.
	private async Task PrefetchMethods(Goal goal, IReadOnlyList<int> stepIndexes, GoalDeciderAnswers cached)
	{
		var questions = new Dictionary<string, DeciderQuestion>();
		var descriptions = new Dictionary<string, ClassDescription>();

		foreach (var index in stepIndexes)
		{
			var step = goal.GoalSteps[index];

			var module = ModuleForStep(step, cached);
			ClassDescription? classDescription = null;
			if (module != null && !descriptions.TryGetValue(module, out classDescription))
			{
				var programType = typeHelper.GetRuntimeType(module);
				var (described, error) = programType == null ? (null, null) : new ClassDescriptionHelper().GetClassDescription(programType);
				if (error == null && described != null) descriptions[module] = classDescription = described;
			}

			if (module == null || classDescription == null) continue;
			// One method means there is nothing to choose, same rule as NarrowToDecidedMethod.
			if (classDescription.Methods.Select(m => m.MethodName).Distinct().Count() <= 1) continue;

			questions[QuestionKey(step)] = new DeciderQuestion(
				$"Step {step.Index + 1} of this goal is `{step.Text.Trim()}`. It uses the module {module}. Which method of that module does step {step.Index + 1} call?",
				MethodCriteria(classDescription));
		}
		if (questions.Count == 0) return;

		var started632 = System.Diagnostics.Stopwatch.StartNew();
		var (answers, error2) = await decider.Choose(GoalState(goal), questions);
		deciderReport.RecordDeciderCall(goal, started632.Elapsed);
		if (error2 != null || answers == null)
		{
			logger.Value.LogWarning($"Decider could not choose methods for {goal.GoalName} in one request, each step will ask on its own: {error2?.Message}");
			return;
		}

		foreach (var index in stepIndexes)
		{
			var step = goal.GoalSteps[index];
			if (!answers.TryGetValue(QuestionKey(step), out var answer)) continue;
			cached.SetMethod(step, new MethodChoice(answer.Choice, answer.Confidence, answer.Probabilities));
		}
		logger.Value.LogDebug($"Decider chose methods for {cached.MethodCount} steps of {goal.GoalName} in one request");

	}

	// The module a step will end up on, when that is already known without asking the llm: either
	// the developer named it, or the decider just chose it with enough confidence.
	private string? ModuleForStep(GoalStep step, GoalDeciderAnswers cached)
	{
		var requested = GetUserRequestedModule(step);
		if (requested.Count == 1) return requested[0];

		var choice = cached.Module(step);
		if (choice == null || choice.Confidence < DeciderConfidenceThreshold) return null;
		return typeHelper.GetRuntimeType(choice.Module) == null ? null : choice.Module;
	}

	private List<string> StepVariables(GoalStep step)
	{
		return variableHelper.GetVariables(step.Text, memoryStack).Select(v => "%" + v.Path.Trim('%') + "%").Distinct().ToList();
	}

	private static string QuestionKey(GoalStep step) => "step" + step.Index;

	// Every step of the goal, so a question about one step is answered knowing the rest, even when
	// only a few steps are being rebuilt.
	private static string GoalState(Goal goal)
	{
		var text = new StringBuilder($"This is a plang goal called {goal.GoalName}. Its steps are numbered.\n\n");
		foreach (var step in goal.GoalSteps)
		{
			text.AppendLine($"step {step.Index + 1}: {step.Text.Trim()}");
		}
		return text.ToString();
	}

	private async Task<(GoalStep Step, IBuilderError? Error)> BuildStepInformation(Goal goal, GoalStep step, int stepIndex, List<string> excludeModules, IBuilderError? prevError = null)
	{
		// A module the user named in the step ([db], [ui]) is not a decision, it is an instruction.
		var userRequestedModule = GetUserRequestedModule(step);
		if (excludeModules != null)
		{
			foreach (var excludedModule in excludeModules) userRequestedModule.Remove(excludedModule);
		}
		if (userRequestedModule.Count == 1)
		{
			return (ApplyDerivedStep(goal, step, stepIndex, userRequestedModule[0], 1.0), null);
		}

		// First attempt goes to the decider. A retry (prevError set) means the decider's module did
		// not build, so the retry takes the llm path, which upgrades the model for exactly that case.
		var deciderSetting = AppContext.GetData("decider") as string;
		if (deciderSetting != "off" && prevError == null && !goal.IsSystem)
		{
			// The goal's modules are usually already decided, in one request, by PrefetchModules.
			// A miss is not a failure: the step asks for itself, which is what happened before.
			// Answers from an excludeModules retry are never cached, because prevError is set then.
			ModuleChoice? choice;
			IError? deciderError = null;
			choice = deciderCache.ForGoal(goal).Module(step);
			// The prefetched answer was given before any module was excluded. A step that comes back
			// here because its module did not build must not be handed that same module again.
			if (choice != null && excludeModules != null && excludeModules.Contains(choice.Module)) choice = null;
			if (choice == null)
			{
				(choice, deciderError) = await decider.ChooseModule(step.Text, typeHelper.GetModulesDictionary(excludeModules));
			}
			if (deciderError != null)
			{
				logger.Value.LogWarning($"{step.LineNumber}: Decider failed, falling back to llm: {deciderError.Message}");
			}
			else if (choice != null && IsConditionWithOtherModule(step, choice.Module))
			{
				logger.Value.LogInformation($"{step.LineNumber}: Decider chose {choice.Module} ({choice.Confidence:0.00}) for a step that starts with if, falling back to llm");
			}
			else if (choice != null && IsRedirectWithWebCrawler(step, choice.Module))
			{
				logger.Value.LogInformation($"{step.LineNumber}: Decider chose {choice.Module} ({choice.Confidence:0.00}) for a redirect, falling back to llm");
			}
			else if (choice != null && choice.Confidence >= DeciderConfidenceThreshold && typeHelper.GetRuntimeType(choice.Module) != null)
			{
				logger.Value.LogInformation($"{step.LineNumber}: Decider chose {choice.Module} ({choice.Confidence:0.00}) for {step.Text.Trim(['\n', '\r', '\t']).MaxLength(80)}");
				return (ApplyDerivedStep(goal, step, stepIndex, choice.Module, choice.Confidence), null);
			}
			else if (choice != null)
			{
				var contenders = string.Join(", ", choice.Probabilities.OrderByDescending(p => p.Value).Take(4).Select(p => $"{p.Key.Replace("PLang.Modules.", "")} {p.Value:0.00}"));
				logger.Value.LogInformation($"{step.LineNumber}: Decider confidence {choice.Confidence:0.00} for {choice.Module} is below {DeciderConfidenceThreshold}, falling back to llm. Contenders: {contenders}");
			}
		}

		LlmRequest llmQuestion = GetBuildStepInformationQuestion(goal, step, excludeModules, prevError);

		logger.Value.LogInformation($"{step.LineNumber}: Find module for {step.Text.Trim(['\n', '\r', '\t']).MaxLength(80)}");

		var moduleLlmStarted = System.Diagnostics.Stopwatch.StartNew();
		(var stepInformation, var llmError) = await llmServiceFactory.CreateHandler().Query<StepInformation>(llmQuestion);
		deciderReport.RecordLlmCall(goal, moduleLlmStarted.Elapsed);
		if (llmError != null) return (step, new BuilderError(llmError, false));
		if (stepInformation == null) return (step, new BuilderError("Didn't get any information"));

		if (stepInformation.Modules == null || stepInformation.Modules.Count == 0)
		{
			return (step, GetStepInformationError(step));
		}

		var module = stepInformation.Modules?.FirstOrDefault();
		if (module == null || module == "N/A")
		{
			return (step, GetStepInformationError(step));
		}
		var moduleType = typeHelper.GetRuntimeType(module);
		if (moduleType == null)
		{
			return (step, new InvalidModuleStepError(module, $"ModuleType {module} does not exist.", step, FixSuggestion: "Choose a module from list provided in <modules>"));
		}
		if (IsConditionWithOtherModule(step, module))
		{
			return (step, new StepBuilderError($"The step starts with `if`, it is a condition and is built with {ConditionalModule}, not {module}. The goal it calls runs only when the condition is true.", step, "ConditionNotConditionalModule", Retry: true));
		}
		if (IsRedirectWithWebCrawler(step, module))
		{
			return (step, new StepBuilderError($"The step is a redirect of the web request's visitor, built with PLang.Modules.WebserverModule, not {module}, which opens a browser on the server.", step, "RedirectNotWebCrawler", Retry: true));
		}

		step.ModuleType = module;
		step.Name = stepInformation.StepName;
		step.Confidence = PLang.Utils.JsonConverters.ConfidenceConverter.Parse(stepInformation.Confidence);
		step.Inconsistency = stepInformation.Inconsistency;
		step.UserIntent = stepInformation.ExplainUserIntent;
		step.Description = stepInformation.StepDescription;
		step.PrFileName = GetPrFileName(stepIndex, step.Name);
		step.AbsolutePrFilePath = Path.Join(goal.AbsolutePrFolderPath, step.PrFileName);
		step.RelativePrPath = Path.Join(goal.RelativePrFolderPath, step.PrFileName);
		step.LlmRequest = llmQuestion;
		step.Number = stepIndex;
		step.RunOnce = GoalHelper.RunOnce(goal);
		return (step, null);

	}


	private const string ConditionalModule = "PLang.Modules.ConditionalModule";

	// A step that starts with `if` is a condition. Built with another module (e.g. CallGoalModule for
	// `if %x% == 1 then call goal Y`) it would run its action unconditionally. A module the user named
	// in the step ([code] if ...) is respected and never reaches this check.
	private static bool IsConditionWithOtherModule(GoalStep step, string? module)
	{
		if (!System.Text.RegularExpressions.Regex.IsMatch(step.Text ?? "", @"^\s*(-\s*)?if\s", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return false;
		return !string.Equals(module, ConditionalModule, StringComparison.OrdinalIgnoreCase);
	}

	// `redirect to "/"` sends the visitor of a web request elsewhere. Built as the webcrawler's NavigateToUrl it opened a
	// browser on the server instead. A step that wants the browser names it (`[webcrawler] ...`).
	private const string WebCrawlerModule = "PLang.Modules.WebCrawlerModule";
	private static bool IsRedirectWithWebCrawler(GoalStep step, string? module)
	{
		if (!string.Equals(module, WebCrawlerModule, StringComparison.OrdinalIgnoreCase)) return false;
		return System.Text.RegularExpressions.Regex.IsMatch(step.Text ?? "", @"^\s*(-\s*)?redirect\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
	}

	private int GetErrorCount(GoalStep step, IBuilderError error)
	{
		ErrorCount.TryGetValue(step.Text, out List<IBuilderError>? errors);
		if (errors == null) errors = new();

		errors.Add(error);
		ErrorCount!.AddOrReplace(step.Text, errors);
		return errors.Count;

	}

	private StepBuilderError GetStepInformationError(GoalStep step)
	{
		ErrorCount.TryGetValue(step.Text, out var errors);
		string errorCount = "";
		if (errors != null && errors.Count > 0)
		{
			errorCount = $"I tried {errors.Count} times. The last reason: {errors[^1].Message}";
		}

		string noBuildErrorMessage = $@"Could not find module for {step.Text}. {errorCount}";
		string fixSuggestions = $@"
Try defining the step in more detail.

You have 3 options:
	- Rewrite your step to fit better with a modules that you have installed. 
		How to write the step? Get help here https://github.com/PLangHQ/plang/blob/main/Documentation/modules/README.md
	- Install an App from that can handle your request and call that
	- Build your own module. This requires a C# developer knowledge

Builder will continue on other steps but not this one: ({step.Text}).
";
		return new StepBuilderError(noBuildErrorMessage, step, HelpfulLinks: "https://github.com/PLangHQ/plang/blob/main/Documentation/modules/README.md", Retry: false, FixSuggestion: fixSuggestions);
	}

	private string GetPrFileName(int stepIndex, string stepName)
	{
		var strStepNr = (stepIndex + 1).ToString().PadLeft(2, '0');
		return strStepNr + ". " + stepName + ".pr";
	}

	// The decider only answers "which module". The name, description and intent the llm used to
	// write are derived instead: the name from the step text, the description is the step, and the
	// intent is left empty so the method builder does not present the raw step as disambiguated.
	private GoalStep ApplyDerivedStep(Goal goal, GoalStep step, int stepIndex, string module, double confidence)
	{
		step.ModuleType = module;
		step.Confidence = confidence;
		step.Inconsistency = null;
		step.UserIntent = null;
		step.Name = DeriveStepName(step.Text);
		step.Description = step.Text.Trim();
		step.PrFileName = GetPrFileName(stepIndex, step.Name);
		step.AbsolutePrFilePath = Path.Join(goal.AbsolutePrFolderPath, step.PrFileName);
		step.RelativePrPath = Path.Join(goal.RelativePrFolderPath, step.PrFileName);
		step.LlmRequest = null;
		step.Number = stepIndex;
		step.RunOnce = GoalHelper.RunOnce(goal);
		return step;
	}

	// The step number prefix already makes the .pr file name unique, so the name only needs to be
	// readable and safe on every file system: ascii words from the step, a handful of them.
	private static string DeriveStepName(string text)
	{
		var cleaned = System.Text.RegularExpressions.Regex.Replace(text ?? "", "[^a-zA-Z0-9]+", " ").Trim().ToLowerInvariant();
		var name = string.Join("_", cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(6));
		if (name.Length > 40) name = name.Substring(0, 40).TrimEnd('_');
		return string.IsNullOrEmpty(name) ? "step" : name;
	}




	private async Task<(GoalStep step, IBuilderError? error)> BuildStepProperties(Goal goal, GoalStep step, Instruction instruction)
	{
		// The goal's properties are usually already built, in the same request as its description,
		// before any step gets here. A miss is not a failure: the step asks for itself, as before.
		var prebuilt = deciderCache.ForGoal(goal).Properties(step);
		if (prebuilt != null)
		{
			return ApplyStepProperties(goal, step, instruction, prebuilt);
		}

		LlmRequest llmQuestion = await GetBuildStepPropertiesQuestion(goal, step, instruction);

		logger.Value.LogInformation($"  - Building properties for {step.Text.Trim(['\n', '\r', '\t']).MaxLength(80)}");

		// This one was not counted, so the report showed a goal making fewer llm calls than it does:
		// one per step for the step's properties was invisible, which made any comparison of the
		// per step and batched paths read wrong.
		var propertiesStarted = System.Diagnostics.Stopwatch.StartNew();
		(var stepProperties, var llmError) = await llmServiceFactory.CreateHandler().Query<StepProperties>(llmQuestion);
		deciderReport.RecordLlmCall(goal, propertiesStarted.Elapsed);
		if (llmError != null) return (step, new StepBuilderError(llmError, step));

		if (stepProperties == null) return (step, new StepBuilderError($"Could not get answer from LLM.", step));

		return ApplyStepProperties(goal, step, instruction, stepProperties);
	}

	// Shared by the per step answer and the batched one, so a step built either way is validated
	// and limited the same: a goal named in an error handler still has to resolve to a real goal,
	// and a method that forbids caching still gets none.
	private (GoalStep, IBuilderError?) ApplyStepProperties(Goal goal, GoalStep step, Instruction instruction, StepProperties stepProperties)
	{
		(stepProperties, var error) = ValidateGoalPaths(stepProperties, step);
		if (error != null) return (step, error);

		(bool canBeCached, bool canHaveErrorHandling, bool canBeAsync) = GetMethodSettings(step, instruction);

		// `on error line call X` also came back as a handler (key `line`), and then with handlers for goals the step
		// never names, which would swallow its errors.
		if (Regex.IsMatch(step.Text, @"\bon\s+error\s+lines?\b", RegexOptions.IgnoreCase))
		{
			stepProperties.ErrorHandlers?.RemoveAll(h => string.Equals(h.Key, "line", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(h.Key, "lines", StringComparison.OrdinalIgnoreCase)
				|| (h.GoalToCall?.Name != null && !step.Text.Contains(h.GoalToCall.Name.TrimStart('/').Split('/')[^1], StringComparison.OrdinalIgnoreCase)));
			if (stepProperties.ErrorHandlers?.Count == 0) stepProperties = stepProperties with { ErrorHandlers = null };
		}

		// A retry after a rejected handler came back with ErrorHandlers null and the build passed,
		// so an `on error` clause the step spelled out was silently dropped. The step's words are
		// the contract: a clause in the text is a handler in the properties.
		if (canHaveErrorHandling)
		{
			int clauses = CountOnErrorClauses(step.Text);
			int handlers = stepProperties.ErrorHandlers?.Count ?? 0;
			if (clauses > handlers)
			{
				return (step, new StepBuilderError($"The step has {clauses} `on error` clause(s) but {handlers} ErrorHandler(s) were built. Every `on error` clause is one handler, in the order written; write all of them.", step));
			}
		}

		if (canHaveErrorHandling && stepProperties.ErrorHandlers != null)
		{
			// `on incoming call Allow`, `on closed call Reconnect`, `on start call X` name goals that are parameters of the
			// method. Read as an error handler, a failed connect called Allow and went on.
			var eventGoals = Regex.Matches(step.Text, @"\bon\s+(?!error\b)[a-z]+(?:\s+[a-z]+){0,2}\s+(?:call|run)\s+(?:goal\s+)?([\w/\\.]+)", RegexOptions.IgnoreCase)
				.Select(m => m.Groups[1].Value.TrimEnd(',', '.'))
				.ToList();
			var misread = stepProperties.ErrorHandlers.FirstOrDefault(h => h.GoalToCall?.Name != null
				&& eventGoals.Contains(h.GoalToCall.Name.TrimStart('/'), StringComparer.OrdinalIgnoreCase)
				&& !Regex.IsMatch(step.Text, @"\bon\s+error\b[^,]*?\bcall\s+(?:goal\s+)?/?" + Regex.Escape(h.GoalToCall.Name.TrimStart('/')) + @"\b", RegexOptions.IgnoreCase));
			if (misread != null)
			{
				return (step, new StepBuilderError($"`{misread.GoalToCall!.Name}` is called by an `on ... call` clause that is not `on error`, so it is a parameter of the method (an event goal), not an ErrorHandler. Only `on error` clauses are ErrorHandlers.", step));
			}

			SetRetryDelayFromText(step.Text, stepProperties.ErrorHandlers);
		}

		step.ErrorHandlers = (canHaveErrorHandling) ? stepProperties.ErrorHandlers : null;
		step.WaitForExecution = (canBeAsync) ? stepProperties.WaitForExecution : true;
		step.LoggerLevel = GetLoggerLevel(stepProperties.LoggerLevel);
		// cannot put caching on caching module
		step.CacheHandler = (canBeCached) ? CompleteCachingHandler(step, stepProperties.CachingHandler) : null;

		return (step, null);
	}

	private static readonly Regex CacheForRegex = new(@"\bcache\w*\s+(for\s+)?(?<n>\d+(\.\d+)?)\s*(?<unit>ms|milliseconds?|s|sec|seconds?|m|min|minutes?|h|hours?|d|days?)\b", RegexOptions.IgnoreCase);

	/// <summary>
	/// A caching handler without a time caches nothing. An answer can come back that way (a batch of steps answered with
	/// an empty handler), so the time is read from the step's `cache for 10 minutes`. The key stays as the step wrote it;
	/// with none, the runtime keys the cache by the step and the values of the variables it reads.
	/// </summary>
	private static CachingHandler? CompleteCachingHandler(GoalStep step, CachingHandler? handler)
	{
		var match = CacheForRegex.Match(step.Text ?? "");
		if (handler == null && !match.Success) return null;
		handler ??= new CachingHandler();

		if (handler.TimeInMilliseconds <= 0 && match.Success)
		{
			var n = double.Parse(match.Groups["n"].Value, System.Globalization.CultureInfo.InvariantCulture);
			var unit = match.Groups["unit"].Value.ToLowerInvariant();
			double ms = unit switch
			{
				"ms" or "millisecond" or "milliseconds" => n,
				"s" or "sec" or "second" or "seconds" => n * 1000,
				"m" or "min" or "minute" or "minutes" => n * 60_000,
				"h" or "hour" or "hours" => n * 3_600_000,
				_ => n * 86_400_000,
			};
			handler.TimeInMilliseconds = (long)ms;
		}
		if (handler.TimeInMilliseconds <= 0) return null;
		if (string.IsNullOrWhiteSpace(handler.CacheKey)) handler.CacheKey = null;
		return handler;
	}

	/// <summary>
	/// `retry 3 times over 1 minute` is 3 tries spread over the minute: 20 seconds between them. The llm gave 20000, 60000
	/// or nothing for the same words, so the step's words set it.
	/// </summary>
	public static void SetRetryDelayFromText(string stepText, List<ErrorHandler> handlers)
	{
		var match = Regex.Match(stepText, @"\bretry\s+(\d+)\s+times?\s+over\s+(\d+(?:\.\d+)?)\s*(ms|milliseconds?|s|secs?|seconds?|m|mins?|minutes?|h|hours?|d|days?)\b", RegexOptions.IgnoreCase);
		if (!match.Success) return;

		int count = int.Parse(match.Groups[1].Value);
		double amount = double.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
		string unit = match.Groups[3].Value.ToLowerInvariant();
		double totalMs = unit switch
		{
			"ms" or "millisecond" or "milliseconds" => amount,
			"s" or "sec" or "secs" or "second" or "seconds" => amount * 1000,
			"m" or "min" or "mins" or "minute" or "minutes" => amount * 60_000,
			"h" or "hour" or "hours" => amount * 3_600_000,
			_ => amount * 86_400_000
		};
		if (count <= 0) return;

		var handler = handlers.FirstOrDefault(h => h.RetryHandler?.RetryCount == count) ?? handlers.FirstOrDefault(h => h.RetryHandler != null);
		if (handler == null) return;
		handler.RetryHandler!.RetryCount = count;
		handler.RetryHandler.RetryDelayInMilliseconds = (int)Math.Min(int.MaxValue, totalMs / count);
	}

	private (StepProperties, IBuilderError?) ValidateGoalPaths(StepProperties stepProperties, GoalStep step)
	{
		for (int i =0;i<stepProperties.ErrorHandlers?.Count;i++)
		{
			var errorHandler = stepProperties.ErrorHandlers[i];

			// The runtime matches Key "*" before it looks at StatusCode, so a handler written as
			// {StatusCode: 503, Key: "*"} catches every error, not the one the step named. The same
			// clause built as {Key: "503"} in the step next to it. The status code is the key.
			if (errorHandler.StatusCode != null && errorHandler.Key == "*")
			{
				return (stepProperties, new StepBuilderError($"Error handler has StatusCode {errorHandler.StatusCode} together with Key \"*\". Key \"*\" matches every error. Leave Key null when the handler is for a status code.", step));
			}

			// An http error carries the reason phrase as its Key, "Not Found", never the number, so a
			// handler keyed "404" matches nothing. The number belongs in StatusCode.
			if (!string.IsNullOrEmpty(errorHandler.Key) && int.TryParse(errorHandler.Key, out var numericKey))
			{
				return (stepProperties, new StepBuilderError($"Error handler has Key \"{errorHandler.Key}\". A status code goes in StatusCode as a number ({numericKey}) with Key null; Key is for named errors such as FileNotFound.", step));
			}

			if (errorHandler.GoalToCall == null) continue;

			(var goalFound, var error) = GoalHelper.GetGoalPath(step, errorHandler.GoalToCall, goalParser.GetGoals(), prParser.GetSystemGoals());
			if (error != null) return (stepProperties, new BuilderError(error) {  Retry = false });

			if (goalFound != null)
			{
				errorHandler.GoalToCall.Path = goalFound.RelativePrPath;
				stepProperties.ErrorHandlers[i] = errorHandler;
			}
		}
		return (stepProperties, null);
	}

	private string? GetLoggerLevel(string? loggerLevel)
	{
		if (loggerLevel == null) return null;

		loggerLevel = loggerLevel.ToLower();
		if (loggerLevel == "error" || loggerLevel == "warning" || loggerLevel == "information" || loggerLevel == "debug" || loggerLevel == "trace") return loggerLevel;
		return null;
	}

	private async Task<LlmRequest> GetBuildStepPropertiesQuestion(Goal goal, GoalStep step, Instruction instruction)
	{

		(bool canBeCached, bool canHaveErrorHandling, bool canBeAsync) = GetMethodSettings(step, instruction);

		var stepInformationSystemPath = fileSystem.Path.Join(fileSystem.SystemDirectory, "modules", "StepPropertiesSystem.llm");
		if (!fileSystem.File.Exists(stepInformationSystemPath))
		{
			throw new Exception($"StepPropertiesSystem.llm is missing from system. It should be located at {stepInformationSystemPath}");
		}
		var content = fileSystem.File.ReadAllText(stepInformationSystemPath);

		var templateProgram = engine.GetProgram<Modules.TemplateEngineModule.Program>();

		Dictionary<string, object> variables = new();
		variables.Add("canBeCached", canBeCached);
		variables.Add("canHaveErrorHandling", canHaveErrorHandling);
		variables.Add("canBeAsync", canBeAsync);

		var obj = new { Name = instruction.Function.Name, Parameters = instruction.Function.Parameters, ReturnValue = instruction.Function.ReturnValues };
		variables.Add("function", obj);

		(var system, var error) = await templateProgram.RenderContent(content, stepInformationSystemPath, variables);


		var stepPropertiesScheme = TypeHelper.GetJsonSchema(typeof(StepProperties));

		List<LlmMessage> promptMessage = new();
		promptMessage.Add(new LlmMessage("system", system));
		promptMessage.Add(new LlmMessage("user", step.Text));

		var llmRequest = new LlmRequest("StepPropertiesBuilder", promptMessage);
		llmRequest.Step = step;
		llmRequest.Goal = goal;
		llmRequest.scheme = stepPropertiesScheme;

		if (step.PrFileName == null || GoalBuilder.ShouldRebuild(step)) llmRequest.Reload = true;
		return llmRequest;


	}

	private (bool, bool, bool) GetMethodSettings(GoalStep step, Instruction instruction)
	{
		bool canBeCached = true;
		bool canHaveErrorHandling = true;
		bool canBeAsync = true;

		var moduleType = typeHelper.GetRuntimeType(step.ModuleType);
		var gf = instruction.Function as GenericFunction;
		if (moduleType == null || gf == null)
		{
			return (canBeCached, canHaveErrorHandling, canBeAsync);
		}

		var method = moduleType.GetMethods(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault(p => p.Name == gf.Name);
		if (method == null)
		{
			return (canBeCached, canHaveErrorHandling, canBeAsync);
		}

		var attribute = method.GetCustomAttribute<MethodSettingsAttribute>();
		if (attribute != null)
		{
			canBeCached = attribute.CanBeCached;
			canHaveErrorHandling = attribute.CanHaveErrorHandling;
			canBeAsync = attribute.CanBeAsync;
		}

		// A method such as throw is not given error handlers the step does not ask for. One the step does write,
		// `throw error "x"` with `on error call Recover`, is kept as on any step.
		canHaveErrorHandling |= CountOnErrorClauses(step.Text) > 0;

		return (canBeCached, canHaveErrorHandling, canBeAsync);
	}

	/// <summary>The `on error` clauses the step writes. Quoted text is a value, and `on error line call X` (start
	/// process) is a parameter of the step.</summary>
	internal static int CountOnErrorClauses(string text)
	{
		var unquoted = Regex.Replace(text, "\"[^\"]*\"|'[^']*'", "\"\"");
		return Regex.Matches(unquoted, @"\bon\s+error\b(?!\s+lines?\b)", RegexOptions.IgnoreCase).Count;
	}



	private LlmRequest GetBuildStepInformationQuestion(Goal goal, GoalStep step, List<string> excludeModules, IBuilderError? prevError = null)
	{
		// user might define in his step specific module.

		var modulesAvailable = typeHelper.GetModulesAsString(excludeModules);
		
		var userRequestedModule = GetUserRequestedModule(step);
		if (excludeModules != null)
		{
			if (excludeModules.Count == 1 && userRequestedModule.Count == 1 && userRequestedModule.FirstOrDefault(p => p.Equals(excludeModules[0])) != null)
			{
				throw new BuilderStepException($"Could not map {step.Text} to {userRequestedModule[0]}");
			}
			foreach (var excludedModule in excludeModules)
			{
				userRequestedModule.Remove(excludedModule);
			}
		}

		if (userRequestedModule.Count > 0)
		{
			modulesAvailable = string.Join(", ", userRequestedModule);
		}
		var jsonScheme = TypeHelper.GetJsonSchema(typeof(StepInformation));

		var stepInformationSystemPath = fileSystem.Path.Join(fileSystem.SystemDirectory, "modules", "StepInformationSystem.llm");
		if (!fileSystem.File.Exists(stepInformationSystemPath))
		{
			throw new Exception($"StepInformationSystem.llm is missing from system. It should be located at {stepInformationSystemPath}");
		}
		var system = fileSystem.File.ReadAllText(stepInformationSystemPath);
		
		string assistant = $@"This is a list of modules you can choose from
<modules>
{modulesAvailable}
<modules>
";
		var variablesInStep = variableHelper.GetVariables(step.Text, memoryStack);
		if (variablesInStep.Count > 0)
		{
			assistant += $@"
<variables>
{string.Join(",", variablesInStep.Select(p => p.Path + $"({p.Type})"))}
<variables>
";
		}


		List<LlmMessage> promptMessage = new();
		promptMessage.Add(new LlmMessage("system", system));
		promptMessage.Add(new LlmMessage("assistant", assistant));
		promptMessage.Add(new LlmMessage("user", step.Text));

		if (prevError != null)
		{
			promptMessage.Add(new LlmMessage("assistant", ErrorHelper.MakeForLlm(prevError)));
		}

		var llmRequest = new LlmRequest("StepInformationBuilder", promptMessage);
		llmRequest.Step = step;
		llmRequest.Goal = goal;
		llmRequest.scheme = jsonScheme;
		if (prevError != null)
		{
			// upgrade model because of error
			llmRequest.model = "gpt-4o";
			llmRequest.Reload = true;
		}

		if (step.PrFileName == null || (excludeModules != null && excludeModules.Count > 0) || GoalBuilder.ShouldRebuild(step)) llmRequest.Reload = true;
		return llmRequest;
	}

	public async Task<IBuilderError?> LoadVariablesIntoMemoryStack(IGenericFunction gf, MemoryStack memoryStack, ISettings settings, string? moduleType = null)
	{
		if (gf.ReturnValues != null && gf.ReturnValues.Count > 0)
		{
			// The type the module method returns; the llm's guess (returnValue.Type) only when the method returns object.
			Type? methodValueType = null;
			if (!string.IsNullOrEmpty(moduleType))
			{
				var program = typeHelper.GetRuntimeType(moduleType);
				var methods = program?.GetMethods().Where(m => m.Name == gf.Name).ToList();
				if (methods?.Count == 1) methodValueType = MethodHelper.ValueTypeOf(methods[0]);
			}
			for (int i = 0; i < gf.ReturnValues.Count; i++)
			{
				var returnValue = gf.ReturnValues[i];
				memoryStack.PutForBuilder(returnValue.VariableName, (i == 0 && methodValueType != null) ? methodValueType : returnValue.Type);
			}
		}

		LoadParameters(gf, memoryStack);
		return null;
	}

	// A variable a parameter names (e.g. the list of `go through %products%`) is known to later steps while building.
	// It is the variable in the parameter's value; the name of the C# parameter is no variable.
	private void LoadParameters(IGenericFunction gf, MemoryStack memoryStack)
	{
		if (gf == null || gf.Parameters == null || gf.Parameters.Count == 0) return;

		foreach (var parameter in gf.Parameters)
		{
			if (!VariableHelper.IsVariable(parameter.Value)) continue;
			var name = parameter.Value!.ToString()!;
			// only a plain variable, not a path into one (%list[0].name%)
			if (!System.Text.RegularExpressions.Regex.IsMatch(name, @"^%[\w!]+%$")) continue;
			var existing = memoryStack.GetObjectValue(name, false);
			if (existing.Initiated || (existing.Type != null && existing.Type != typeof(Nullable))) continue;
			memoryStack.PutForBuilder(name, null);
		}
	}

	protected string GetVariablesInStep(GoalStep step)
	{
		var variables = variableHelper.GetVariables(step.Text, memoryStack);
		string vars = "";
		foreach (var variable in variables)
		{
			if (variable.Initiated)
			{
				vars += variable.Name + "(" + variable.Value + "), ";
			}
		}
		return vars;
	}

	private List<string> GetUserRequestedModule(GoalStep step)
	{
		// `call X ...` where X is a goal of the app is a goal call. `call /tools/Fetch url="http://..."` was built as an
		// http get of the url and `call Chat message=%m%` as the llm module, so the goal never ran.
		var callMatch = Regex.Match(step.Text.Trim(), @"^call\s+(?:goal\s+)?[""']?([\w/\\.]+?)[""']?(?=[\s,]|$)", RegexOptions.IgnoreCase);
		// Not `call X in %child%` or `in parent`: that X runs in another app, also when this app has a goal X too.
		if (callMatch.Success && step.Goal != null && !Regex.IsMatch(step.Text, @"\bin\s+(?:%[^%\s]+%|parent\b)", RegexOptions.IgnoreCase))
		{
			try
			{
				var (calledGoal, _) = GoalHelper.GetGoalPath(step, new GoalToCallInfo(callMatch.Groups[1].Value), goalParser.GetGoals(), prParser.GetSystemGoals());
				if (calledGoal != null) return ["PLang.Modules.CallGoalModule"];
			}
			catch { }
		}

		// `answer %callback% with %x%` answers a question a peer asked over iroh. It was built as `return`, which answers
		// nobody, so the peer waited for ever.
		if (Regex.IsMatch(step.Text.Trim(), @"^answer\s+%[^%]+%\s+with\b", RegexOptions.IgnoreCase))
		{
			return ["PLang.Modules.IrohModule"];
		}

		var modules = typeHelper.GetRuntimeModules();
		List<string> forceModuleType = new List<string>();
		var match = Regex.Match(step.Text.Trim(), @"^\[[\w]+\]", RegexOptions.IgnoreCase | RegexOptions.Multiline);
		if (match.Success)
		{
			var matchValue = match.Value.ToLower().Replace("[", "").Replace("]", "");
			List<string> userRequestedModules = new List<string>();
			var module = modules.FirstOrDefault(p => p.FullName.Equals(matchValue, StringComparison.OrdinalIgnoreCase));
			if (module != null)
			{
				userRequestedModules.Add(module.FullName);
			}
			else
			{
				foreach (var tmp in modules)
				{
					if (tmp.FullName != null && tmp.FullName.Replace("PLang.Modules.", "").ToLower().Contains(matchValue.ToLower()))
					{
						userRequestedModules.Add(tmp.FullName.Replace(".Program", ""));
					}
				}
			}
			if (userRequestedModules.Count == 1)
			{
				forceModuleType.Add(userRequestedModules[0]);
			}
			else if (userRequestedModules.Count > 1)
			{
				forceModuleType = userRequestedModules;
			}
		}
		return forceModuleType;
	}
}

