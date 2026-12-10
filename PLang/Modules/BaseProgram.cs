using Epiforge.Extensions.Components;
using IdGen;
using LightInject;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.Extensions.Logging;
using Nethereum.Contracts.QueryHandlers.MultiCall;
using Nethereum.Hex.HexConvertors;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Org.BouncyCastle.Asn1.Cmp;
using PLang.Attributes;
using PLang.Building.Model;
using PLang.Container;
using PLang.Errors;
using PLang.Errors.AskUser;
using PLang.Errors.Builder;
using PLang.Errors.Methods;
using PLang.Errors.Runtime;
using PLang.Events.Types;
using PLang.Exceptions;
using PLang.Exceptions.AskUser;
using PLang.Interfaces;
using PLang.Models;
using PLang.Modules.DbModule;
using PLang.Runtime;
using PLang.SafeFileSystem;
using PLang.Services.LlmService;
using PLang.Services.OutputStream;
using PLang.Services.OutputStream.Sinks;
using PLang.Utils;
using System;
using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static PLang.Modules.BaseBuilder;
using Instruction = PLang.Building.Model.Instruction;

namespace PLang.Modules
{
	public abstract class BaseProgram
	{

		protected MemoryStack memoryStack;
		protected Goal goal;
		protected GoalStep goalStep;
		protected Instruction instruction;
		protected PLangAppContext appContext;
		protected PLangContext context;
		protected VariableHelper variableHelper;
		protected ITypeHelper typeHelper;
		protected IGenericFunction function;
		protected ILlmServiceFactory llmServiceFactory;
		protected ILogger logger;
		protected IServiceContainer container;
		protected IAppCache appCache;
		protected IPLangFileSystem fileSystem;
		protected MethodHelper methodHelper;
		protected IFileAccessHandler fileAccessHandler;
		protected ISettings settings;
		protected IEngine engine;
		protected IPLangContextAccessor contextAccessor;
		// Read when used, not in the constructor: a module is constructed for every step, and each
		// AppContext.TryGetSwitch takes the process wide AppContext lock (19% of the lock contention
		// at 100 requests a second), while few modules ever look at these.
		protected bool IsBuilder => AppContext.TryGetSwitch("Builder", out bool isBuilder) && isBuilder;
		protected bool IsDebugMode => AppContext.TryGetSwitch(ReservedKeywords.Debug, out bool isDebugMode) && isDebugMode;
		public HttpContext? HttpContext
		{
			get
			{
				return context.HttpContext;
			}
		}
		public Goal Goal { get { return goal; } }

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
		public BaseProgram()
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
		{
		}

		public void Init(IServiceContainer container, Goal goal, GoalStep step, Instruction instruction, IPLangContextAccessor contextAccessor)
		{
			long start = StepClock.Now();
			this.container = container;

			this.logger = container.GetInstance<ILogger>();
			logger.LogTrace($"        - Init on BaseProgram - {StepClock.Ms(start)}");

			
			this.appContext = container.GetInstance<PLangAppContext>();			
			this.appCache = container.GetInstance<IAppCache>();
			this.fileSystem = container.GetInstance<IPLangFileSystem>();
			this.settings = container.GetInstance<ISettings>();			
			this.engine = container.GetInstance<IEngine>();

			this.contextAccessor = contextAccessor;
			this.context = contextAccessor.Current;
			this.memoryStack = context.MemoryStack;
			this.goal = goal;
			this.goalStep = step;
			this.instruction = instruction;
			this.memoryStack.Goal = goal;

			logger.LogTrace($"        - Set vars - {StepClock.Ms(start)}");
			
			this.typeHelper = container.GetInstance<ITypeHelper>();
			this.llmServiceFactory = container.GetInstance<ILlmServiceFactory>();
			this.methodHelper = container.GetInstance<MethodHelper>();

			this.fileAccessHandler = container.GetInstance<IFileAccessHandler>();
			logger.LogTrace($"        - Done init - {StepClock.Ms(start)}");
		}

		public IServiceContainer Container { get { return container; } }

		public bool HasError { get; set; }
		public virtual async Task<(object? ReturnValue, IError? Error)> Run()
		{
			instruction.Function.Instruction = instruction;
			instruction.Step = goalStep;
			return await RunFunction(instruction.Function);

		}

		private T GetModule<T>() where T : BaseProgram
		{
			return (T)container.GetInstance(typeof(T));
		}

		public void SetStep(GoalStep step)
		{
			this.goalStep = step;
			this.goal = step.Goal;
		}
		public void SetGoal(Goal goal)
		{
			this.goal = goal;
		}
		public async Task<(object? ReturnValue, IError? Error)> RunFunction(IGenericFunction function)
		{
			var result = await RunFunctionInternal(function);
			if (result.Error != null)
			{
				if (result.ReturnValue == null && result.Error is not IErrorHandled)
				{
					UnsetReturnVariables(function);
				}
				context.CallStack.AddError(result.Error);
			}
			return result;
		}

		// A step that failed and gave nothing has no result, so a 'write to %x%' must not keep an earlier one. A variable
		// that holds more than the step's result is left as it is: one the step also reads, a path (%user.name%,
		// %app.x%, %Settings.X%) and a %!x% variable.
		private void UnsetReturnVariables(IGenericFunction function)
		{
			if (function.ReturnValues == null || function.ReturnValues.Count == 0) return;
			if (GetType().GetMethods().Any(p => p.Name == function.Name && p.IsDefined(typeof(ReturnValueIsInput)))) return;

			var parameterTree = JArray.FromObject(function.Parameters ?? []);
			// The implementation of a code step lists its own return values and the llm's reasoning: neither is a read.
			foreach (var property in parameterTree.Descendants().OfType<JProperty>().Where(p => p.Name is "ReturnValues" or "Reasoning").ToList())
			{
				property.Remove();
			}
			var parameters = parameterTree.ToString(Formatting.None);

			foreach (var returnValue in function.ReturnValues)
			{
				var name = VariableHelper.Clean(returnValue.VariableName).Trim('%');
				if (name.Length == 0 || name.StartsWith("!") || name.Contains('.') || name.Contains('[')) continue;
				// %name% in a parameter, or a 'ref name' argument of a code step.
				var read = $@"(%\s*|\bref\s+[^\s,()]+\s+){Regex.Escape(name)}(?![\p{{L}}\p{{N}}_])";
				if (Regex.IsMatch(parameters, read, RegexOptions.IgnoreCase)) continue;

				memoryStack.Unset(name);
			}
		}

		public async Task<(object? ReturnValue, IError? Error)> RunFunctionInternal(IGenericFunction function) { 
			long start = StepClock.Now();
			Dictionary<string, object?>? parameterValues = null;
			this.function = function; // this is to give sub classes access to current function running.
			try
			{
				logger.LogTrace($"       - Get method {function.Name} - {StepClock.Ms(start)}");
				MethodInfo? method = await methodHelper.GetMethod(this, function);
				if (method == null)
				{
					return (null, new StepError($"Could not load method {function.Name} to run", goalStep, "MethodNotFound", 500));
				}

				logger.LogTrace($"       - Method:{goalStep.ModuleType}.{method.Name}({method.GetParameters()}) - {StepClock.Ms(start)}");

				//TODO: Should move this caching check up the call stack. code is doing to much work before returning cache
				if (await LoadCached(method, function)) return (null, null);

				if (method.ReturnType != typeof(Task) && method.ReturnType.BaseType != typeof(Task))
				{
					return (new Error($"The method {method.Name} does not return Task. Method that are called must return Task"), null);
				}
				logger.LogTrace($"       - Loading parameter values - {StepClock.Ms(start)}");

				(parameterValues, var error) = methodHelper.GetParameterValues(method, function);
				if (error != null) return (null, error);

				logger.LogTrace($"       - Have parameter values, calling Invoke - {StepClock.Ms(start)}");
				
				// This is for memoryStack event handler. Should find a better way
				context.AddOrReplace(ReservedKeywords.Goal, goal);

				Task? task = null;
				try
				{
					if (context.Mocks.Count > 0)
					{
						task = RunMockIfMatch(goalStep, function, parameterValues);
					}

					if (task == null)
					{
						task = method.FastInvoke(this, parameterValues.Values.ToArray()) as Task;
					}
				}
				catch (System.ArgumentException ex)
				{
					if (ex.Message.Contains("converted to type"))
					{
						string type = ex.Message.Substring(ex.Message.IndexOf("to type") + 9).Replace("'", "").TrimEnd('.');
						var parameter = method.GetParameters().FirstOrDefault(p => p.ParameterType.FullName == type);
						if (parameter != null)
						{
							var functionParameter = function.Parameters?.FirstOrDefault(p => p.Name == parameter.Name);
							if (functionParameter != null)
							{
								return (null, new InvalidParameterError(function.Name, $"{functionParameter.Value} is not corrent value to call {function.Name}. It should be type of {type}. Is the step loading {functionParameter.Value} correct?", goalStep, FixSuggestion: $"Check if the step that loads {functionParameter.Value} is correctly mapped."));
							}
						}
					}
					return (null, new InvalidParameterError(function.Name, ex.Message, goalStep, FixSuggestion: "Step is likely built on an older verion of plang. Try to rebuild code"));
				}

				if (task == null)
				{
					logger.LogWarning("Method called is not an async function. Make sure it is defined as 'public async Task' or 'public async Task<YourReturnType>'");
					return (null, null);
				}

				if (goalStep.WaitForExecution)
				{
					try
					{
						await task;
					}
					catch (Exception ex)
					{
						int i = 0;
					}
				}

				logger.LogTrace($"       - Invoke done - {StepClock.Ms(start)}");

				if (task.Status == TaskStatus.Canceled)
				{
					return (null, new CancelledError(goal, goalStep, function));
				}
				if (task.Status == TaskStatus.Faulted && task.Exception != null)
				{
					var ex = task.Exception.InnerException ?? task.Exception;
					if (ex is FileAccessException fa)
					{
						return await HandleFileAccess(fa);
					}

					if (ex is MissingSettingsException mse)
					{
						var engine = ((ServiceContainer)container).GetInstance<IEngine>();
						error = await MissingSettingsHelper.HandleMissingSetting(engine, context, mse);
						if (error != null) return (null, error);

						return await RunFunction(function);
					}

					if (ex is ExceptionWrapper carried)
					{
						return (null, new ProgramError(carried.Message, goalStep, function, parameterValues, carried.Key, carried.StatusCode, ex, carried.FixSuggestion, carried.HelpfulLinks));
					}
					var pe = new ProgramError(ex.Message, goalStep, function, parameterValues, Exception: ex, Key: ex.GetType().FullName ?? "ProgramError");

					return (null, pe);
				}

				if (!goalStep.WaitForExecution || method.ReturnType == typeof(Task))
				{
					return (null, null);
				}

				(object? result, error, var properties) = GetValuesFromTask(task);
				(result, error) = await HandleError(result, error);

				// With an error, null is no result rather than a result that is null: nothing is written.
				if (error == null || result != null)
				{
					SetReturnValue(function, result, properties);
				}

				if (error == null)
				{
					await SetCachedItem(result);
				}

				return (result, error);

			}
			catch (Exception ex)
			{
				if (ex is MissingSettingsException mse)
				{
					var error = await MissingSettingsHelper.HandleMissingSetting(engine, context, mse);
					if (error != null) return (null, error);

					return await RunFunction(function);
				}
				// An error thrown as an exception (ExceptionWrapper) keeps its key and status.
				if (ex is ExceptionWrapper carried)
				{
					return (null, new ProgramError(carried.Message, goalStep, function, parameterValues, carried.Key, carried.StatusCode, ex, carried.FixSuggestion, carried.HelpfulLinks));
				}

				var pe = new ProgramError(ex.Message, goalStep, function, parameterValues, Key: ex.GetType().FullName ?? "ProgramError", 500, Exception: ex);

				return (null, pe);
			}
		}

		private Task<(object?, IError?)>? RunMockIfMatch(GoalStep goalStep, IGenericFunction function, Dictionary<string, object?> parameterValues)
		{
			var mockMethods = context.Mocks.Where(p => p.ModuleType == goalStep.ModuleType + ".Program" && p.MethodName == function.Name);
			if (!mockMethods.Any()) return null;

			foreach (var mockMethod in mockMethods)
			{
				// a mock that names no parameters answers every call to the method
				if (mockMethod.Parameters == null || mockMethod.Parameters.Count == 0)
				{
					mockMethod.GoalToCall.Parameters.AddOrReplace(parameterValues);
					return engine.RunGoal(mockMethod.GoalToCall, goal, context);
				}
				else
				{
					bool isMatch = false;
					foreach (var parameter in mockMethod.Parameters)
					{
						if (parameterValues.ContainsKey(parameter.Key) && parameterValues[parameter.Key]?.Equals(parameter.Value) == true)
						{
							isMatch = true;
						} else if (parameter.Value?.ToString() != null && 
								parameter.Value.ToString()?.EndsWith("*") == true && 
								parameterValues[parameter.Key]?.ToString()?.StartsWith(parameter.Value.ToString().TrimEnd('*').TrimEnd('.')) == true)
						{
							isMatch = true;
						}
						else if (parameter.Value?.ToString() != null &&
								parameter.Value.ToString()?.StartsWith("*") == true &&
								parameterValues[parameter.Key]?.ToString()?.EndsWith(parameter.Value.ToString().TrimStart('*').TrimStart('.')) == true)
						{
							isMatch = true;
						}
						else
						{
							isMatch = false;
						}
					}
					if (isMatch)
					{
						mockMethod.GoalToCall.Parameters.AddOrReplace(parameterValues);
						return engine.RunGoal(mockMethod.GoalToCall, goal, context);
					}

				}
			}
			return null;
		}

		private async Task<(object? ReturnValue, IError? error)> HandleError(object? result, IError? error)
		{
			if (error == null || error is EndGoal) return (result, error);

			if (error.Goal == null) error.Goal = goal;
			if (error.Step == null) error.Step = goalStep;
			if (error is ProgramError pe && pe.GenericFunction is null) pe.GenericFunction = function;

			//only add variables on first error
			if (error is not Return && error.Variables.Count == 0)
			{
				var variables = VariableHelper.GetVariablesInText(error.Step.Text);
				foreach (var variable in variables)
				{
					try
					{
						error.Variables.Add(memoryStack.GetObjectValue(variable));
					}
					catch (MissingSettingsException)
					{
						// A setting in the step that has no value, e.g. the 'write to' target of the failed step.
					}
					catch (Exception e)
					{
						Console.WriteLine($"Error getting variable:{variable} - exceptin:{e}");
					}
				}
			}


			if (error is AskUserError aue)
			{
				(var isHandled, var handlerError) = await HandleAskUser(aue);

				if (isHandled) return await RunFunction(function);

				return (result, ErrorHelper.GetMultipleError(error, handlerError));
			}
			if (function.ReturnValues != null)
			{
				var errorReturnValue = function.ReturnValues.FirstOrDefault(p => p.VariableName.Replace("%", "").Equals("!error"));
				if (errorReturnValue != null)
				{
					result = error;
					error = null;
				}
			}

			return (result, error);

		}

		private async Task<(bool, IError?)> HandleAskUser(AskUserError aue)
		{
			var (answer, error) = await AskUser.GetAnswer(engine, context, aue.Message);
			if (error != null) return (false, error);

			(var isHandled, error) = await aue.InvokeCallback([answer]);
			if (error is AskUserError aueSecond)
			{
				return await HandleAskUser(aueSecond);
			}
			return (isHandled, error);
		}

		private async Task<(object?, IError?)> HandleFileAccess(FileAccessException fa)
		{
			var fileAccessHandler = container.GetInstance<IFileAccessHandler>();
			var engine = container.GetInstance<IEngine>();

			// A goal that another program asked this app to run has no one to answer: the question went to the app's own
			// output and the caller waited until its timeout. The step fails at once and says what to grant.
			if (RunOrigin.IsExternal)
			{
				return (null, new ProgramError($"{fa.AppName} is trying to access {fa.Path}, and a goal run for a call from outside cannot ask for access.",
					goalStep, function, Key: "FileAccessNotGranted", StatusCode: 403,
					FixSuggestion: $"Grant the access in the app before it starts listening, e.g. `- give access to \"{fa.Path}\"` (or a folder above it) in the Start goal."));
			}

			string message = fa.Message;
			if (context.DebugMode)
			{
				message = $"[Debug: {goalStep.Text.Replace("%", "\\%")} - {goalStep.RelativeGoalPath}:{goalStep.LineNumber}]\n\n" + message;
			}
			(var answer, var error) = await AskUser.GetAnswer(engine, context, message);
			if (error != null) return (null, error);

			(var isHandled, error) = await fileAccessHandler.ValidatePathResponse(fa.AppName, fa.Path, answer?.ToString(), engine.FileSystem.Id);
			if (error?.Key == FileAccessHandler.FileAccessDeniedKey)
			{
				return (null, new ProgramError(error.Message, goalStep, function, Key: error.Key, StatusCode: error.StatusCode, FixSuggestion: error.FixSuggestion));
			}
			if (error != null) return (null, error);

			if (isHandled) return await RunFunction(function);

			// No usable answer, e.g. a daemon whose stdin is closed reads an empty line. The step cannot
			// run without the access, so it fails instead of leaving its return variable empty.
			return (null, new ProgramError($"{fa.AppName} is trying to access {fa.Path}, and the question asking for access got no answer.",
				goalStep, function, Key: "FileAccessNotGranted", StatusCode: 403,
				FixSuggestion: $"Grant the access in the app before this step, e.g. `- give access to \"{fa.Path}\"` (or a folder above it), or run the app where the question can be answered."));
		}

		// Reflection on the task type is the same for every call of a method, so it is read once per task type:
		// the generic argument, the Result property and the fields of the result type. The result type check
		// that used a dynamic call site and ToString() is cached per runtime type.
		private sealed class TaskReader
		{
			public TaskReader(Type taskType)
			{
				ReturnArgument = taskType.GetGenericArguments().FirstOrDefault();
				ResultProperty = taskType.GetProperty("Result");
				Fields = ReturnArgument?.GetFields() ?? Array.Empty<FieldInfo>();
			}
			public Type? ReturnArgument { get; }
			public PropertyInfo? ResultProperty { get; }
			public FieldInfo[] Fields { get; }
		}
		private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, TaskReader> taskReaders = new();
		private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, bool> valueTupleTypes = new();
		internal static int TaskReaderCount => taskReaders.Count;
		internal static int ValueTupleTypeCount => valueTupleTypes.Count;
		private static bool IsValueTupleType(Type type) => valueTupleTypes.GetOrAdd(type, static t => t.ToString().Contains("ValueTuple"));

		private (object? returnValue, IError? error, Properties? Properties) GetValuesFromTask(Task task)
		{

			Type taskType = task.GetType();
			var reader = taskReaders.GetOrAdd(taskType, static t => new TaskReader(t));
			var returnArguments = reader.ReturnArgument;
			if (returnArguments == null) return (null, null, null);

			if (returnArguments == typeof(IError))
			{
				var resultTask = task as Task<IError?>;
				return (null, resultTask?.Result, null);
			}
			if (returnArguments == typeof(Properties))
			{
				var resultTask = task as Task<Properties?>;
				return (null, null, resultTask?.Result);
			}

			object? value = null;
			IError? error = null;
			Properties? properties = null;

			var resultProperty = reader.ResultProperty;
			if (resultProperty == null)
			{
				throw new Exception("This should not happen trying to get Result");
			}


			var rawResult = resultProperty.GetValue(task);
			if (rawResult == null)
			{
				return (null, null, null);
			}
			if (rawResult is IError resultError) return (null, resultError, null);
			if (rawResult is Properties resultProperties) return (null, null, resultProperties);

			// Used to be `(dynamic?)rawResult` with a dynamic call site per step; the same checks on object.
			object result = rawResult;
			if (!IsValueTupleType(result.GetType()))
			{
				if (returnArguments is IError)
				{
					error = result as IError;
				}
				else if (returnArguments is Properties)
				{
					properties = result as Properties;
				}
				else
				{
					if (result is Return @return)
					{
						value = @return.Variables;
					}
					else
					{
						value = result;
					}
				}

			}
			else
			{

				var fields = reader.Fields;
				if (fields.Length == 0) throw new Exception("This should not happen, fields is 0 length from Task<,,>");

				foreach (var field in fields)
				{
					var fieldValue = field.GetValue(result);
					if (field.FieldType == typeof(IError))
					{
						error = fieldValue as IError;
						if (error is Return r)
						{
							if (r.ReturnVariables.Count == 1)
							{
								value = r.ReturnVariables[0];
							}
							else
							{
								value = r.ReturnVariables;
							}
							error = null;
						}
					}
					else if (field.FieldType == typeof(Properties))
					{
						properties = fieldValue as Properties;
					}
					else
					{
						value = fieldValue;
					}

				}
			}
			return (value, error, properties);
		}

		/// <summary>
		/// Writes one 'write to %x%' target. When the target is a path (%user.id%, %a.b[0]%) it has to
		/// go through the string overload, which resolves the path. The ObjectValue overload stores it
		/// as a flat variable literally named "user.id", which %user.id% can never read because reading
		/// walks user -> id. That is why 'write to %user.id%' silently did nothing while
		/// 'set %user.id%' worked. Names without a path keep the previous behaviour exactly.
		/// </summary>
		private void PutReturnValue(string variableName, object? value, Properties? properties)
		{
			var name = VariableHelper.Clean(variableName);
			if (name.Contains(".") || name.Contains("["))
			{
				memoryStack.Put(variableName, value, properties: properties, goalStep: goalStep);
				return;
			}
			memoryStack.Put(new ObjectValue(variableName, value, properties: properties), goalStep);
		}

		private void SetReturnValue(IGenericFunction function, object? result, Properties? properties)
		{
			//if (function.ReturnValues == null || function.ReturnValues.Count == 0) return;
			// `write to %!app.%name%%`: the name is composed for this run; the function, which is cached, keeps what was written.
			var returnValues = (function.ReturnValues ?? []).Select(p => p with { VariableName = memoryStack.ComposeName(p.VariableName) }).ToList();

			if (result == null)
			{
				foreach (var returnValue in returnValues)
				{
					memoryStack.Put(returnValue.VariableName, null, properties: properties, goalStep: goalStep);
				}
			}
			else if (result is List<ObjectValue> objectValues)
			{
				if (returnValues.Count == 0)
				{
					foreach (var objectValue in objectValues)
					{
						if (properties != null) objectValue.Properties = properties;
						memoryStack.Put(objectValue, goalStep);
					}
				}
				else
				{
					if (returnValues.Count == 1 && objectValues.Count == 1)
					{
						var objectValue = objectValues[0];

						PutReturnValue(returnValues[0].VariableName, objectValue.Value, properties);
					}
					else if (returnValues.Count == 1 && objectValues.Count > 1)
					{
						Dictionary<string, object> dict = new();
						foreach (var ov in objectValues)
						{
							dict.AddOrReplace(ov.Name, ov.Value);
						}
						PutReturnValue(returnValues[0].VariableName, dict, properties);
					}
					else
					{
						foreach (var returnValue in returnValues)
						{
							object? value = objectValues.FirstOrDefault(p => p.IsName(returnValue.VariableName));
							if (value == null) value = objectValues;

							if (value is ObjectValue ov)
							{
								memoryStack.Put(ov, goalStep);
							}
							else
							{
								PutReturnValue(returnValue.VariableName, value, properties);
							}
						}
					}
				}
			}
			else if (result is ObjectValue objectValue)
			{
				if (returnValues.Count == 0)
				{
					if (properties != null) objectValue.Properties = properties;
					memoryStack.Put(objectValue, goalStep);
				}
				else
				{
					foreach (var returnValue in returnValues)
					{
						PutReturnValue(returnValue.VariableName, objectValue.Value, objectValue.Properties);
					}

				}
			}
			else if (result is Table table)
			{
				if (returnValues.Count == 1)
				{
					memoryStack.Put(returnValues[0].VariableName, table, properties: properties, goalStep: goalStep);
				}
				else
				{
					foreach (var returnValue in returnValues)
					{
						var key = table.ColumnNames.FirstOrDefault(p => p.Replace("%", "").ToLower() == returnValue.VariableName.Replace("%", "").ToLower());
						if (key == null)
						{
							memoryStack.Put(returnValue.VariableName, table, properties: properties, goalStep: goalStep);
							continue;
						}

						memoryStack.Put(returnValue.VariableName, table[0][key], properties: properties, goalStep: goalStep);
					}
				}

			}
			else
			{
				foreach (var returnValue in returnValues)
				{
					memoryStack.Put(returnValue.VariableName, result, properties: properties, goalStep: goalStep);
				}
			}
		}

		/// <summary>
		/// The key the step is cached under. A key the step wrote (`cache "countT" for 10 minutes`) is used with its
		/// %variables% loaded. With none, the key is the step (goal and step number) and the values of every %variable%
		/// the step reads, hashed: `where status = %status%` is cached once for "open" and once for "closed", and a
		/// setting or sensitive value is never kept in a key.
		/// </summary>
		private string? GetCacheKey()
		{
			var written = goalStep?.CacheHandler?.CacheKey;
			if (!string.IsNullOrEmpty(written))
			{
				var loaded = memoryStack.LoadVariables(written)?.ToString();
				return string.IsNullOrEmpty(loaded) ? written : loaded;
			}
			if (goalStep == null || goal == null) return null;

			var key = new System.Text.StringBuilder();
			key.Append(goal.RelativePrFolderPath).Append('#').Append(goalStep.Number);
			foreach (var variable in VariableHelper.GetVariablesInText(goalStep.Text ?? "").Distinct(StringComparer.OrdinalIgnoreCase))
			{
				object? value;
				try { value = memoryStack.LoadVariables(variable); } catch (Exception) { value = null; }
				key.Append('\n').Append(variable).Append('=').Append(JsonConvert.SerializeObject(value));
			}
			var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key.ToString())));
			return ".cache/" + hash.ToLowerInvariant();
		}

		private async Task SetCachedItem(object? result)
		{
			if (result == null || goalStep == null || goalStep.CacheHandler == null) return;

			long time = goalStep.CacheHandler?.TimeInMilliseconds ?? 0;
			if (time <= 0) return;

			var cacheKey = GetCacheKey();
			if (string.IsNullOrEmpty(cacheKey)) return;

			// The value is cached, not the variable holding it: a cached ObjectValue put back into the same variable on a
			// hit became its own value, and reading it overflowed the stack.
			if (result is ObjectValue objectValue) result = objectValue.Value;
			if (result == null) return;

			if (goalStep.CacheHandler?.Location == "disk")
			{
				string path;
				if (cacheKey.AdjustPathToOs().StartsWith(fileSystem.Path.DirectorySeparatorChar))
				{
					path = fileSystem.Path.Join(fileSystem.GoalsPath, cacheKey).AdjustPathToOs();
				}
				else
				{
					path = fileSystem.Path.Join(goal.AbsoluteGoalFolderPath, cacheKey).AdjustPathToOs();
				}

				var dirName = fileSystem.Path.GetDirectoryName(path);
				if (dirName != null && !fileSystem.Directory.Exists(dirName))
				{
					fileSystem.Directory.CreateDirectory(dirName);
				}
				if (fileSystem.File.Exists(path))
				{
					fileSystem.File.Delete(path);
				}
				fileSystem.File.WriteAllText(path, JsonConvert.SerializeObject(result));
			}
			else
			{
				if (goalStep.CacheHandler?.CachingType == 0)
				{
					await appCache.Set(cacheKey, result, TimeSpan.FromMilliseconds((double)time));
				}
				else
				{
					await appCache.Set(cacheKey, result, DateTime.Now.AddMilliseconds((double)time));
				}
			}
		}

		private async Task<bool> LoadCached(MethodInfo method, IGenericFunction function)
		{
			if (goalStep?.CacheHandler == null || goalStep.CacheHandler.TimeInMilliseconds <= 0) return false;

			if (method.ReturnType == typeof(Task) || !goalStep.WaitForExecution)
			{
				if (!goalStep.WaitForExecution)
				{
					logger.LogWarning($"It is not possible to cache {method.Name} since it is not waiting for the execution.");
				}
				if (method.ReturnType == typeof(Task))
				{
					logger.LogWarning($"It is not possible to cache {method.Name} since it does not return value.");
				}
			}
			else
			{
				if (function.ReturnValues == null) return false;

				var cacheKey = GetCacheKey();
				if (string.IsNullOrEmpty(cacheKey)) return false;

				if (goalStep.CacheHandler?.Location == "disk")
				{
					string path;
					if (cacheKey.AdjustPathToOs().StartsWith(fileSystem.Path.DirectorySeparatorChar))
					{
						path = fileSystem.Path.Join(fileSystem.GoalsPath, cacheKey).AdjustPathToOs();
					}
					else
					{
						path = fileSystem.Path.Join(goal.AbsoluteGoalFolderPath, cacheKey).AdjustPathToOs();
					}

					if (!fileSystem.File.Exists(path)) return false;

					if (fileSystem.FileInfo.New(path).LastWriteTime < DateTime.Now.AddMilliseconds(-goalStep.CacheHandler.TimeInMilliseconds))
					{
						fileSystem.File.Delete(path);
						return false;
					}

					var txt = fileSystem.File.ReadAllText(path);
					var data = JsonConvert.DeserializeObject(txt);

					foreach (var returnValue in function.ReturnValues)
					{
						logger.LogTrace($"Cache was hit for {goalStep.CacheHandler.CacheKey}");
						memoryStack.Put(memoryStack.ComposeName(returnValue.VariableName), data, goalStep: goalStep);
					}
					return true;

				}
				else
				{
					var obj = await appCache.Get(cacheKey);
					if (obj is ObjectValue cachedObjectValue) obj = cachedObjectValue.Value;
					if (obj != null && function.ReturnValues != null && function.ReturnValues.Count > 0)
					{
						foreach (var returnValue in function.ReturnValues)
						{
							logger.LogTrace($"Cache was hit for {goalStep.CacheHandler.CacheKey}");
							memoryStack.Put(memoryStack.ComposeName(returnValue.VariableName), obj, goalStep: goalStep);
						}
						return true;
					}
				}
			}


			return false;
		}



		//TODO: should create a cleanup here to kill processes correctly
		// Registers on the root engine's registry, so a listener started on a rented engine keeps the app alive too.
		protected void KeepAlive(object instance, string key, string? name = null)
		{
			engine.KeepAliveRegistry.Add(key, name ?? key, instance);
		}

		public void RemoveKeepAlive(object instance, string key)
		{
			engine.KeepAliveRegistry.Remove(instance, key);
		}

		protected void RegisterForPLangUserInjections(string type, string pathToDll, bool globalForWholeApp = false, string? environmentVariable = null, string? environmentVariableValue = null)
		{
			this.container.RegisterForPLangUserInjections(type, pathToDll, globalForWholeApp, environmentVariable, environmentVariableValue);
		}

		public virtual async Task<(string info, IError? error)> GetAdditionalAssistantErrorInfo()
		{
			return (string.Empty, null);
		}
		public virtual async Task<string> GetAdditionalSystemErrorInfo()
		{
			return "";
		}


		protected string GetPath(string? path)
		{
			return PathHelper.GetPath(path, fileSystem, this.Goal);
		}
		protected string GetSystemPath(string? path)
		{
			return PathHelper.GetSystemPath(path, fileSystem, this.Goal);
		}

		public IError? TaskHasError(Task<(IEngine, object? Variables, IError? error)> task)
		{

			if (task.Exception != null)
			{
				var exception = task.Exception.InnerException ?? task.Exception;
				return new Error(exception.Message, Exception: exception);
			}

			return task.Result.error;
		}
		public async Task<(T?, IError?)> GetProgramModuleAsync<T>() where T : BaseProgram
		{
			var program = container.GetInstance<T>();
			program.Init(container, goal, goalStep, instruction, contextAccessor);
			if (program is IAsyncConstructor constructor)
			{
				var error = await constructor.AsyncConstructor();
				if (error != null)
				{
					return (null, error);
				}
			}
			return (program, null);
		}
		public T GetProgramModule<T>() where T : BaseProgram
		{
			var program = container.GetInstance<T>();
			program.Init(container, goal, goalStep, instruction, contextAccessor);
			if (program is IAsyncConstructor constructor)
			{
				throw new Exception("Must use GetProductModuleAsync");
			}
			return program;
		}


		public static void NotEmpty(string? value, [CallerArgumentExpression("value")] string? paramName = null)
		{
			if (string.IsNullOrWhiteSpace(value))
				throw new ArgumentException($"{paramName} cannot be null or empty.", paramName);
		}
		/*
		public T? GetVariable<T>(string? variableName = null) where T : class
		{
			if (goalStep != null)
			{
				var obj = goalStep.GetVariable<T>(variableName);
				if (obj != null) return obj;
			}

			if (goal == null) return null;
			return goal.GetVariable<T>(variableName);
		}

		public List<T>? GetVariables<T>()
		{
			if (goalStep != null)
			{
				var list = goalStep.GetVariables().Where(p => p.GetType() == typeof(T)).Select(p => (T)p.Value).ToList();
				if (list != null && list.Count > 0) return list;
			}
			return goal.GetVariables().Where(p => p.GetType() == typeof(T)).Select(p => (T) p.Value).ToList();
		}

		public void RemoveVariable<T>(string? variableName = null) where T : class
		{
			if (goalStep.RemoveVariable<T>(variableName)) return;

			goal.RemoveVariable<T>(variableName);
			
		}

		public void RemoveVariables<T>()
		{
			var variables = goal.GetVariables().Where(p => p.GetType() == typeof(T));
			foreach (var variable in variables)
			{
				goal.RemoveVariable(variable.VariableName);
			}

		}

		public void AddVariable<T>(T? value, Func<Task>? func = null, string? variableName = null) {
			if (goal == null) return;	
			goal.AddVariable<T>(value, func, variableName);
		}*/
	}
}
