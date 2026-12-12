using Jil;
using Microsoft.Extensions.Logging;
using Namotion.Reflection;
using NBitcoin;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Attributes;
using PLang.Building.Model;
using PLang.Building.Parsers;
using PLang.Errors;
using PLang.Errors.Builder;
using PLang.Interfaces;
using PLang.Models;
using PLang.Modules;
using PLang.Runtime;
using PLang.Services.LlmService;
using PLang.Utils;
using PLang.Utils.JsonConverters;
using RazorEngineCore;
using System.Collections;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using static PLang.Modules.BaseBuilder;


namespace PLang.Building
{
	public interface IInstructionBuilder
	{
		Task<(Model.Instruction?, IBuilderError?)> BuildInstruction(StepBuilder stepBuilder, Goal goal, GoalStep step, IBuilderError? previousBuildError = null);
		Task<(Instruction Instruction, IBuilderError? Error)> RunBuilderMethod(GoalStep goalStep, Model.Instruction? instruction, IGenericFunction? gf);
		Task<(Instruction Instruction, IBuilderError? Error)> RunStepValidation(GoalStep step, Instruction instruction, IGenericFunction gf);
		Task<(Instruction Instruction, IBuilderError? Error)> ValidateGoalToCall(GoalStep goalStep, Instruction instruction);
	}

	public class InstructionBuilder : IInstructionBuilder
	{
		private readonly ITypeHelper typeHelper;
		private readonly ILlmServiceFactory llmServiceFactory;
		private readonly IBuilderFactory builderFactory;
		private readonly ILogger logger;
		private readonly IPLangFileSystem fileSystem;
		private MemoryStack memoryStack;
		private readonly PLangContext context;
		private readonly VariableHelper variableHelper;
		private readonly ISettings settings;
		private readonly ProgramFactory programFactory;
		private readonly IGoalParser goalParser;
		private readonly PrParser prParser;
		private readonly MethodHelper methodHelper;
		private readonly IBuilderDecider decider;
		private readonly IBuilderDeciderCache deciderCache;
		private readonly IBuilderDeciderReport deciderReport;

		public InstructionBuilder(ILogger logger, IPLangFileSystem fileSystem, ITypeHelper typeHelper,
			ILlmServiceFactory llmServiceFactory, IBuilderFactory builderFactory,
			IMemoryStackAccessor memoryStackAccessor, IPLangContextAccessor contextAccessor, VariableHelper variableHelper, ISettings settings,
			ProgramFactory programFactory, IGoalParser goalParser, PrParser prParser, MethodHelper methodHelper, IBuilderDecider decider, IBuilderDeciderCache deciderCache, IBuilderDeciderReport deciderReport)
		{
			this.typeHelper = typeHelper;
			this.llmServiceFactory = llmServiceFactory;
			this.builderFactory = builderFactory;
			this.logger = logger;
			this.fileSystem = fileSystem;
			this.memoryStack = memoryStackAccessor.Current;
			this.context = contextAccessor.Current;
			this.variableHelper = variableHelper;
			this.settings = settings;
			this.programFactory = programFactory;
			this.goalParser = goalParser;
			this.prParser = prParser;
			this.methodHelper = methodHelper;
			this.decider = decider;
			this.deciderCache = deciderCache;
			this.deciderReport = deciderReport;
		}
		public Dictionary<string, List<IBuilderError>> ErrorCount { get; set; } = new();

		public async Task<(Model.Instruction?, IBuilderError?)> BuildInstruction(StepBuilder stepBuilder, Goal goal, GoalStep step, IBuilderError? previousBuildError = null)
		{
			try
			{
				var result = await BuildInstructionInternal(stepBuilder, goal, step, previousBuildError);
				if (result.Error == null)
				{
					if (previousBuildError != null)
					{
						logger.LogInformation("  - 👍 Error has been fixed");
					}
					return result;
				}

				if (previousBuildError != null) result.Error.ErrorChain.Add(previousBuildError);
				if (result.Error is IInvalidModuleError ime) return result;

				if (!result.Error.ContinueBuild || !result.Error.Retry) return result;
				if (result.Error.RetryCount < GetErrorCount(step, result.Error)) return (result.Instruction, FunctionCouldNotBeCreated(step));

				logger.LogWarning($"- Error building step, will try again. Error: {result.Error.Message}");
				return await BuildInstruction(stepBuilder, goal, step, result.Error);
			}
			// A missing setting (the llm's or the decider's key) is the step builder's to handle.
			catch (Exception ex2) when (ex2 is not PLang.Exceptions.MissingSettingsException)
			{
				string? innerMessage = ex2.InnerException?.Message;
				if (ex2.InnerException?.InnerException != null)
				{
					innerMessage = ex2.InnerException?.InnerException.Message;
				}
				string error = $@"
<error>
{innerMessage}
{ex2.Message}
<error>

";
				if (step.Instruction?.LlmRequest != null)
				{
					foreach (var llmRequest in step.Instruction.LlmRequest)
					{
						error += $@"<llm_response>
{llmRequest.RawResponse}
<llm_response>";
					}
				}

				return (null, new StepBuilderError(error


, step, ex: ex2, Retry: false, ContinueBuild: false));
			}
		}


		private async Task<(Model.Instruction? Instruction, IBuilderError? Error)> BuildInstructionInternal(StepBuilder stepBuilder, Goal goal, GoalStep step, IBuilderError? previousBuildError = null)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			logger.LogDebug("Building instruction");
			var classInstance = builderFactory.Create(step.ModuleType);
			classInstance.InitBaseBuilder(step, fileSystem, llmServiceFactory, typeHelper, memoryStack, context, variableHelper, logger, decider, deciderCache, deciderReport, goalParser.GetGoals().Select(g => g.GoalName).Distinct().ToList());

			string logInfo = (previousBuildError != null) ? "Retrying to build" : "Build";
			logger.LogInformation(@$"  - {logInfo} using {step.ModuleType}");

			var build = await classInstance.Build(step, previousBuildError);
			if (build.BuilderError != null) return build;

			if (build.Instruction == null || build.Instruction.Function == null)
			{
				return (null, new StepBuilderError($"Could not map {step.Text} to function. Refine your text", step));
			}

			/*
			 * map variables and put into instruction file
			var parameters = new Dictionary<string, object?>();
			parameters.Add("parameters", build.Instruction.Function.Parameters);

			var goalInfo = new GoalToCallInfo("MapVariables") { Path = ".build/modules/MapVariables/00. Goal.pr", Parameters = parameters };
			var callGoal = programFactory.GetProgram<Modules.CallGoalModule.Program>(step);
			var result = await callGoal.RunGoal(goalInfo);
			*/


			var instruction = build.Instruction;
			RemoveErrorHandlerReadAsErrorLine(step, instruction.Function);
			instruction.BuilderVersion = PlangHelper.GetVersion();
			step.Instruction = instruction;

			logger.LogDebug($"Done with instruction - running Builder methods - {stopwatch.ElapsedMilliseconds} ");
			(instruction, var builderError) = await RunStepValidation(step, instruction, instruction.Function);
			if (builderError != null) return (instruction, builderError);

			logger.LogDebug($"Done with builder method - running validate functions - {stopwatch.ElapsedMilliseconds} ");
			// ValidateFunctions run after builder methods since they might change the function

			(var parameterProperties, var returnObjectsProperties, var invalidFunctionError) = methodHelper.ValidateFunctions(step, memoryStack);
			if (invalidFunctionError != null)
			{
				if (previousBuildError?.ErrorChain.Count > 1)
				{
					return (build.Instruction, new InvalidModuleError(step.ModuleType, "Cannot validate function after 2 tries. Try another module.", instruction.Function));
				}
				return (build.Instruction, invalidFunctionError);
			}
			logger.LogDebug($"Done with function validation - putting into memory and writing to file - {stopwatch.ElapsedMilliseconds} ");
			var error = await stepBuilder.LoadVariablesIntoMemoryStack(instruction.Function, memoryStack, settings, step.ModuleType);
			if (error != null) return (build.Instruction, error);

			instruction.ModuleType = step.ModuleType;
			//write properties of objects to instruction file
			instruction.Properties.AddOrReplace("Parameters", parameterProperties);
			instruction.Properties.AddOrReplace("ReturnValues", returnObjectsProperties);

			// since the no invalid function, we can save the instruction file
			WriteInstructionFile(step, instruction);
			logger.LogDebug($"Done with instruction building total time: {stopwatch.ElapsedMilliseconds} ");
			return (instruction, null);
		}

		private int GetErrorCount(GoalStep step, IBuilderError error)
		{
			ErrorCount.TryGetValue(step.RelativePrPath, out List<IBuilderError>? errors);
			if (errors == null) errors = new();

			errors.Add(error);
			ErrorCount!.AddOrReplace(step.RelativePrPath, errors);
			return errors.Count;

		}

		private InstructionBuilderError FunctionCouldNotBeCreated(GoalStep step)
		{
			ErrorCount.TryGetValue(step.RelativePrPath, out var errors);
			string errorCount = "";
			if (errors != null && errors.Count > 0)
			{
				// The reason of the last try is what the user acts on, e.g. "write the action as an indented step".
				errorCount = $"I tried {errors.Count} times. The last reason: {errors[^1].Message}";
			}
			return new InstructionBuilderError($@"Could not create instruction for {step.Text}. {errorCount}", step, step.Instruction,
				Retry: false,
				FixSuggestion: @$"Try defining the step in more detail.

You have 3 options:
	- Rewrite your step to fit better with a modules that you have installed. 
		How to write the step? Get help here https://github.com/PLangHQ/plang/blob/main/Documentation/modules/README.md
	- Install an App from that can handle your request and call that
	- Build your own module. This requires a C# developer knowledge

Builder will continue on other steps but not this one ({step.Text.MaxLength(30, "...")}).
");
		}
		// `on error call X` is the step's error handler. It also came back as onErrorLine = X, which runs X for every line
		// the program writes to standard error. A goal the step names once, in an `on error` clause, is only the handler.
		private void RemoveErrorHandlerReadAsErrorLine(GoalStep step, Modules.BaseBuilder.IGenericFunction function)
		{
			var parameter = function.Parameters?.FirstOrDefault(p => p.Name == "onErrorLine");
			if (parameter?.Value == null) return;

			var name = (parameter.Value as GoalToCallInfo)?.Name ?? (parameter.Value as JObject)?.GetValue("Name", StringComparison.OrdinalIgnoreCase)?.ToString()
				?? parameter.Value as string;
			if (string.IsNullOrEmpty(name)) return;

			var text = Regex.Replace(step.Text, "\"[^\"]*\"|'[^']*'", "\"\"");
			var goal = "/?" + Regex.Escape(name.TrimStart('/')) + @"(?![\w/])";
			if (Regex.Matches(text, @"(?<![\w/])" + goal, RegexOptions.IgnoreCase).Count != 1) return;
			// the clause ends where the next `on ...` begins
			if (!Regex.IsMatch(text, @"\bon\s+error\b(?!\s+lines?\b)(?:(?!\bon\s).)*?\bcall\s+(?:goal\s+)?" + goal, RegexOptions.IgnoreCase | RegexOptions.Singleline)) return;

			function.Parameters!.Remove(parameter);
		}

		private void WriteInstructionFile(GoalStep step, Model.Instruction instruction)
		{
			instruction.Reload = false;

			if (!fileSystem.Directory.Exists(step.Goal.AbsolutePrFolderPath))
			{
				fileSystem.Directory.CreateDirectory(step.Goal.AbsolutePrFolderPath);
			}

			fileSystem.File.WriteAllText(step.AbsolutePrFilePath, JsonConvert.SerializeObject(instruction, GoalSerializer.Settings));
		}


		public async Task<(Instruction Instruction, IBuilderError? Error)> RunStepValidation(GoalStep step, Model.Instruction instruction, IGenericFunction gf)
		{
			if (HasNoValidation()) return (instruction, null);

			(instruction, var builderError) = await RunBuilderMethod(step, instruction, instruction.Function);
			if (builderError != null) return (instruction, builderError);
			
			(instruction, var error) = await ValidateGoalToCall(step, instruction);
			if (error != null) return (instruction, error);

			var reserved = WrittenNames(step, instruction.Function).FirstOrDefault(PLang.Runtime.MemoryStack.IsPredefined);
			if (reserved != null)
			{
				return (instruction, new InstructionBuilderError($"%{reserved}% holds the {reserved.ToLowerInvariant()} of the call and can only be read, a step cannot set it or pass it as a parameter. Use another name, e.g. %user%.",
					step, step.Instruction, Key: "ReservedVariable", Retry: false));
			}

			return (instruction, null);
		}

		// The variable names a step writes to: what it returns into, what `set` assigns and what a goal call passes. A name
		// with a path (%signature.name%) counts as its root.
		public static IEnumerable<string> WrittenNames(GoalStep step, IGenericFunction function)
		{
			var names = new List<string?>();
			names.AddRange(function.ReturnValues?.Select(r => r.VariableName) ?? []);

			foreach (var parameter in function.Parameters ?? [])
			{
				var value = parameter.Value is JToken token ? token : (parameter.Value == null || parameter.Value is string ? null : JToken.FromObject(parameter.Value));
				if (step.ModuleType == "PLang.Modules.VariableModule" && function.Name.StartsWith("Set", StringComparison.Ordinal))
				{
					if (parameter.Name is "key" or "variableName") names.Add(parameter.Value?.ToString());
					if (parameter.Name == "keyValues" && value is JObject keyValues) names.AddRange(keyValues.Properties().Select(p => p.Name));
				}
				if (parameter.Type.EndsWith("GoalToCallInfo") && value is JObject goal
					&& goal.GetValue("Parameters", StringComparison.OrdinalIgnoreCase) is JObject passed)
				{
					names.AddRange(passed.Properties().Select(p => p.Name));
				}
			}

			return names.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n!.Trim().Trim('%').Split('.', '[')[0]);
		}
		public bool HasNoValidation()
		{
			var obj = AppContext.GetData(ReservedKeywords.ParametersAtAppStart);
			if (obj != null && obj is string[] args)
			{
				if (args.Any(p => p.Equals("--novalidation"))) return true;
			}
			return false;
		}
		public async Task<(Instruction Instruction, IBuilderError? Error)> RunBuilderMethod(GoalStep goalStep, Model.Instruction instruction, IGenericFunction gf)
		{
			

			Stopwatch stopwatch = Stopwatch.StartNew();
			logger.LogDebug($"    - Running 'Builder{gf.Name}' - {stopwatch.ElapsedMilliseconds}");

			var runtime = typeHelper.GetRuntimeType(goalStep.ModuleType);
			var error = ValidateRuntimeAttributes(runtime, gf, goalStep);
			if (error != null) return (instruction, error);

			var builder = typeHelper.GetBuilderType(goalStep.ModuleType);
			if (builder == null || gf == null) return (instruction, null);

			
			logger.LogDebug($"    - Have builder type '{goalStep.ModuleType}' - {stopwatch.ElapsedMilliseconds}");
			
			var isValidatedMethod = builder.GetMethod("IsValidated");			
			var defaultValidate = builder.GetMethod("BuilderValidate");
			var method = builder.GetMethod("Builder" + gf.Name);
			

			if (method == null && defaultValidate == null && isValidatedMethod == null) return (instruction, null);

			logger.LogDebug($"    - Create instance of {goalStep.ModuleType} - {stopwatch.ElapsedMilliseconds}");
			var classInstance = builderFactory.Create(goalStep.ModuleType);
			logger.LogDebug($"    - Have instance of {goalStep.ModuleType} - {stopwatch.ElapsedMilliseconds}");

			classInstance.InitBaseBuilder(goalStep, fileSystem, llmServiceFactory, typeHelper, memoryStack, context, variableHelper, logger, decider, deciderCache, deciderReport, goalParser.GetGoals().Select(g => g.GoalName).Distinct().ToList());

			if (isValidatedMethod != null)
			{
				var method2 = classInstance.GetType().GetMethod("IsValidated");
				if (method2 != null)
				{
					var result = method2.Invoke(classInstance, [goalStep, instruction!, gf]);
					if (result is bool b && b)
					{
						return (instruction, null);
					}
				}
			}

			logger.LogDebug($"    - Loaded '{goalStep.ModuleType}' - {stopwatch.ElapsedMilliseconds}");
			if (method != null)
			{
				logger.LogDebug($"    - Running 'Builder{gf.Name}' - {stopwatch.ElapsedMilliseconds}");

				var method2 = classInstance.GetType().GetMethod("Builder" + gf.Name);
				if (method2 == null) return (instruction, null);
				var result = await InvokeMethod(classInstance, method2, goalStep, instruction!, gf);

				logger.LogDebug($"    - Done 'Builder{gf.Name}' - {stopwatch.ElapsedMilliseconds}");

				if (result.Error != null) return result;

				instruction = result.Instruction;
			}

			if (defaultValidate != null)
			{
				logger.LogDebug($"    - Running 'BuilderValidate' - {stopwatch.ElapsedMilliseconds}");
				var method2 = classInstance.GetType().GetMethod("BuilderValidate");
				if (method2 != null)
				{
					var result = await InvokeMethod(classInstance, method2, goalStep, instruction!, gf);
					if (result.Error != null) return result;

					instruction = result.Instruction;
				}
				logger.LogDebug($"    - Done 'BuilderValidate' - {stopwatch.ElapsedMilliseconds}");
			}


			var setAsValidatedMethod = builder.GetMethod("SetAsValidated");
			if (setAsValidatedMethod != null)
			{
				logger.LogDebug($"    - Running 'SetAsValidated' - {stopwatch.ElapsedMilliseconds}");
				var method2 = classInstance.GetType().GetMethod("SetAsValidated");
				if (method2 != null)
				{
					var result = await InvokeMethod(classInstance, method2, goalStep, instruction!, gf);
					if (result.Error != null) return result;

					instruction = result.Instruction;
					if (instruction != null)
					{
						WriteInstructionFile(goalStep, instruction);
					}
				}
				logger.LogDebug($"    - Done 'SetAsValidated' - {stopwatch.ElapsedMilliseconds}");
			}
			/*
			(instruction, var error) = await ValidateGoalToCall(goalStep, instruction);
			if (error != null) return (instruction, new BuilderError(error) { Retry = false });
			*/
				return (instruction, null);
		}

		private IBuilderError? ValidateRuntimeAttributes(Type runtime, IGenericFunction gf, GoalStep? goalStep = null)
		{
			if (string.IsNullOrEmpty(gf.Name) || gf.Name.Equals("n/a", StringComparison.OrdinalIgnoreCase)) return null;
			var runtimeMethods = runtime.GetMethods().Where(p => p.Name.Equals(gf.Name));
			var runtimeMethod = runtimeMethods.FirstOrDefault();

			if (runtimeMethod == null) return new BuilderError($"Method {gf.Name} could not be found in {runtime.FullName}");

			var missingReturn = ValidateWriteToHasReturnValue(gf, goalStep);
			if (missingReturn != null) return missingReturn;

			if (!runtimeMethod.CustomAttributes.Any()) return null;

			var returnRequired = runtimeMethod.CustomAttributes.FirstOrDefault(p => p.AttributeType == typeof(ReturnRequired)) != null;
			if (returnRequired && (gf.ReturnValues == null || gf.ReturnValues.Count == 0))
			{
				return new BuilderError("This step must have ReturnValues");
			}
			return null;
		}

		// "write to %var%" in the step text means the value must be assigned to that variable. When
		// ReturnValues comes back empty the step still runs and computes the right value, but stores
		// it nowhere - the variable stays empty and the goal silently takes the wrong branch. Nothing
		// fails, so the broken .pr gets committed and runs forever. Catch it at build time instead.
		private IBuilderError? ValidateWriteToHasReturnValue(IGenericFunction gf, GoalStep? goalStep)
		{
			if (gf.ReturnValues != null && gf.ReturnValues.Count > 0) return null;

			var text = goalStep?.Text;
			if (string.IsNullOrEmpty(text)) return null;

			// "write %list% to file.csv" / "write out to system" write somewhere else, not to a variable
			if (Regex.IsMatch(text, @"write\s+(out\s+)?%", RegexOptions.IgnoreCase)) return null;

			// "on error write to %error%" captures an error, it is not the function's return value
			if (Regex.IsMatch(text, @"on\s+error\s+write\s+to\s+%", RegexOptions.IgnoreCase)) return null;

			var match = Regex.Match(text, @"write\s+to\s+(%[a-zA-Z0-9_\.\[\]]+%)", RegexOptions.IgnoreCase);
			if (!match.Success) return null;

			var variable = match.Groups[1].Value;
			return new BuilderError(
				$"The step says \"write to {variable}\", so the result of {gf.Name} must be assigned to that variable, " +
				$"but you returned no ReturnValues. Rebuild the function with ReturnValues set, e.g. " +
				$"\"ReturnValues\": [{{ \"Type\": \"object\", \"VariableName\": \"{variable.Trim('%')}\" }}]. " +
				$"Do not drop it: without ReturnValues the step runs and throws the value away, leaving {variable} empty.",
				FixSuggestion: $"Set ReturnValues to the variable {variable} named in the step text.");
		}

		public async Task<(Instruction Instruction, IBuilderError? Error)> ValidateGoalToCall(GoalStep goalStep, Instruction instruction)
		{
			var token = instruction.FunctionJson;

			var settings = new JsonSerializerSettings();
			
				settings.Converters.Add(new PlaceholderPrimitiveConverter());
				settings.Converters.Add(new PlaceholderCollectionConverter());
			
			var serializer = Newtonsoft.Json.JsonSerializer.Create(settings);


			var nodes = JsonHelper.FindTokens(token, "Type", "PLang.Models.GoalToCallInfo", true);
			if (!nodes.Any()) return (instruction, null);
			foreach (var jsonNode in nodes)
			{
				if (jsonNode["Value"]?.Type == JTokenType.Null)
				{
					continue;
				}

				var goalToCall = jsonNode["Value"]!.ToObject<GoalToCallInfo>(serializer);
				if (goalToCall == null)
				{
					throw new Exception($"Expected value to be GoalToCallInfo. {ErrorReporting.CreateIssueShouldNotHappen}");
				}

				// A goal with no name is no goal to call, e.g. an llm answer {"Name": ""} for a condition with a block under it.
				if (string.IsNullOrWhiteSpace(goalToCall.Name))
				{
					jsonNode["Value"] = JValue.CreateNull();
					continue;
				}

				if (goalToCall.Name.Contains("%"))
				{
					logger.LogInformation($"Cannot validate goal to call that is dynamic: {goalToCall.Name} - {goalStep.RelativeGoalPath}:{goalStep.LineNumber}");
					return (instruction, null);
				}

				(var goalFound, var error) = GoalHelper.GetGoalPath(goalStep, goalToCall, goalParser.GetGoals(), prParser.GetSystemGoals());
				// The path was written by an earlier build and the goal has moved since: the name says where it is now.
				if (error != null && !string.IsNullOrEmpty(goalToCall.Path))
				{
					goalToCall.Path = null;
					(goalFound, error) = GoalHelper.GetGoalPath(goalStep, goalToCall, goalParser.GetGoals(), prParser.GetSystemGoals());
				}
				if (error != null)
				{
					// A goal the step names that does not exist is a typo for the developer to fix. A name the step does not
					// contain at all ("Name", "then") is a wrong answer from the llm, built again with the reason.
					var lastSegment = goalToCall.Name.TrimEnd('/').Split('/').Last();
					bool stepNamesIt = System.Text.RegularExpressions.Regex.IsMatch(goalStep.Text ?? "", @"(?<!\w)" + System.Text.RegularExpressions.Regex.Escape(lastSegment) + @"(?!\w)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
					if (stepNamesIt) return (instruction, new BuilderError(error) { Retry = false });

					var goalsInFile = goalStep.Goal?.GoalSteps == null ? "" : string.Join(", ", goalParser.GetGoals()
						.Where(g => g.RelativeGoalPath == goalStep.Goal.RelativeGoalPath).Select(g => g.GoalName));
					return (instruction, new StepBuilderError($"The goal to call \"{goalToCall.Name}\" is not a goal the step names. Use the goal name written in the step after `call` (goals in this file: {goalsInFile}).", goalStep, Retry: true));
				}
				if (goalFound != null)
				{
					//if (goalToCall.Path?.Equals(goalFound.RelativeGoalPath) == true) return (instruction, null);

					goalToCall.Path = goalFound.RelativePrPath;
					jsonNode["Value"] = JToken.FromObject(goalToCall);
				}

			}

			instruction.FunctionJson = token;

			WriteInstructionFile(goalStep, instruction);

			return (instruction, null);
		}

		private async Task<(Instruction Instruction, IBuilderError? Error)> InvokeMethod(BaseBuilder classInstance, MethodInfo method, GoalStep goalStep, Model.Instruction instruction, IGenericFunction gf)
		{
			try
			{
				var result = method.Invoke(classInstance, [goalStep, instruction, gf]);
				if (result is not Task task)
				{
					return (instruction, new BuilderError($"Method {method.Name} must be async"));
				}

				await task;

				Type taskType = task.GetType();
				var returnArguments = taskType.GetGenericArguments();
				if (returnArguments.Length == 0) return (instruction, null);

				if (returnArguments[0] == typeof(IBuilderError))
				{
					var resultTask = task as Task<IBuilderError?>;
					return (instruction, resultTask?.Result);
				}

				if (returnArguments[0] == typeof(Instruction))
				{
					var resultTask = task as Task<Instruction>;
					return (resultTask.Result, null);
				}

				if (returnArguments[0].Name.StartsWith("ValueTuple"))
				{
					var resultTask = task as Task<(Instruction, IBuilderError?)>;
					return resultTask.Result;
				}

				return (instruction, new StepBuilderError("I dont know how to handle return value." + returnArguments.GetType().FullName, goalStep));
			}
			catch (Exception ex)
			{
				return (instruction, new InstructionBuilderError($"Failed to invoke validation method: {goalStep.ModuleType}.{method.Name}", goalStep, instruction,
					"ValidationInvokeFailed", Exception: ex, FixSuggestion: $"Try rebuilding the .pr file: {goalStep.RelativePrPath}", Retry: false));
			}
		}
	}


}
