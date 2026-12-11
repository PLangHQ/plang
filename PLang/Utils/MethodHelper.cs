using Jil;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.Language.Intermediate;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Attributes;
using PLang.Building.Model;
using PLang.Errors;
using PLang.Errors.Builder;
using PLang.Errors.Handlers;
using PLang.Errors.Methods;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Models;
using PLang.Models.ObjectValueConverters;
using PLang.Modules.DbModule;
using PLang.Runtime;
using PLang.Services.CompilerService;
using PLang.Services.SettingsService;
using PLang.Utils.JsonConverters;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Text.RegularExpressions;
using System.Xml;
using static PLang.Modules.BaseBuilder;
using Parameter = PLang.Modules.BaseBuilder.Parameter;

namespace PLang.Utils;

public class MethodHelper
{
	/// <summary>
	/// The type of the value a module method gives the step's `write to %x%`: T of Task&lt;T&gt;, the first item of a tuple
	/// such as (object?, IError?). Null when that is object, an error or nothing, so the caller knows no more than the llm.
	/// </summary>
	public static Type? ValueTypeOf(System.Reflection.MethodInfo? method)
	{
		var type = method?.ReturnType;
		if (type == null || type == typeof(void) || type == typeof(Task) || type == typeof(ValueTask)) return null;
		if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(Task<>) || type.GetGenericTypeDefinition() == typeof(ValueTask<>)))
		{
			type = type.GetGenericArguments()[0];
		}
		if (type.IsGenericType && type.FullName?.StartsWith("System.ValueTuple") == true)
		{
			type = type.GetGenericArguments()[0];
		}
		type = Nullable.GetUnderlyingType(type) ?? type;
		if (type == typeof(object) || typeof(IError).IsAssignableFrom(type)) return null;
		return type;
	}

	private readonly ITypeHelper typeHelper;
	private readonly ILogger logger;
	private readonly IPLangContextAccessor contextAccessor;
	private readonly ISettings settings;
	private sealed record ResolvedMethod(Type ModuleClass, MethodInfo Method);
	private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IGenericFunction, ResolvedMethod> resolvedByFunction = new();
	private static readonly ConcurrentDictionary<string, MethodInfo> cachedMethodInfo = new();

	/// <summary>Entry counts of the static method caches, by name, for runtime diagnostics.</summary>
	internal static Dictionary<string, int> GetCacheCounts() => new()
	{
		["method_helper_resolved_by_function"] = resolvedByFunction.Count(),
		["method_helper_method_info"] = cachedMethodInfo.Count,
		["method_helper_parameters_by_method"] = parametersByMethod.Count,
		["method_helper_handles_variable_by_parameter"] = handlesVariableByParameter.Count,
	};
	public MethodHelper(ITypeHelper typeHelper, ILogger logger, IPLangContextAccessor contextAccessor, ISettings settings)
	{
		this.typeHelper = typeHelper;
		this.logger = logger;
		this.contextAccessor = contextAccessor;
		this.settings = settings;
	}

	public async Task<MethodInfo?> GetMethod(object callingInstance, IGenericFunction function)
	{
		// Fast path: the resolved method is remembered on the (shared) function object of the step, so a
		// freshly rented engine does not redo GetMethods + IsParameterMatch and no key string is built per step.
		// A reloaded goal gets new function objects, so a stale entry cannot be found. The module type is
		// compared because a function object is only valid for the module class it was resolved against.
		var callingType = callingInstance.GetType();
		if (resolvedByFunction.TryGetValue(function, out var resolved) && resolved.ModuleClass == callingType)
		{
			return resolved.Method;
		}

		// Static (shared by all engines): the module class is part of the key, so the cache stays valid
		// across containers.
		string cacheKey = callingType.FullName + "|" + function.Instruction.ModuleType + "_" + function.Name;
		if (function.Parameters != null)
		{
			cacheKey += "_" + string.Join(",", function.Parameters.Select(p => p.Type));
		}
		if (cachedMethodInfo.TryGetValue(cacheKey, out var methodInfo))
		{
			resolvedByFunction.AddOrUpdate(function, new ResolvedMethod(callingType, methodInfo));
			return methodInfo;
		}

		var methods = callingInstance.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public);

		GroupedBuildErrors? error = null;
		var method = methods.FirstOrDefault(p =>
		{
			if (p.Name == function.Name)
			{
				//todo: lot of work done here at runtime
				(var _, error) = IsParameterMatch(p, function.Parameters, function.Instruction.Step);
				if (error.Count == 0) return true;
			}

			return false;
		});
		if (method != null)
		{
			cachedMethodInfo.TryAdd(cacheKey, method);
			resolvedByFunction.AddOrUpdate(function, new ResolvedMethod(callingType, method));
			return method;
		}

		throw new MethodNotFoundException($"Method {function.Name} could not be found that matches with your statement. " + error);
	}


	public record MethodNotFoundResponse(string Text);


	public (
		Dictionary<string, ParameterType>? ParametersProperties,
		Dictionary<string, ParameterType>? ReturnObjectProperties,
		IBuilderError? Errors
		)
			ValidateFunctions(GoalStep step, MemoryStack? memoryStack)
	{

		Dictionary<string, ParameterType>? ParameterProperties = new();
		Dictionary<string, ParameterType>? ReturnObjectProperties = new();

		var function = step.Instruction.Function;
		var module = step.ModuleType;

		var multipleError = new GroupedBuildErrors("InvalidFunction");
		if (string.IsNullOrWhiteSpace(function.Name) || function.Name.ToUpper() == "N/A")
		{
			return (null, null, new InvalidModuleError(module, $"No function in {module} matches the user intent.", function));
		}

		try
		{
			var runtimeType = typeHelper.GetRuntimeType(module);
			if (runtimeType == null)
			{
				return (null, null, new InvalidModuleError(module, $"Could not load {module}.Program", function));
			}

			var instanceFunctions = runtimeType.GetMethods().Where(p => p.Name == function.Name);
			if (instanceFunctions.Count() == 0)
			{
				return (null, null, new InvalidFunctionsError(function.Name, $"Could not find {function.Name} in module", false));
			}


			foreach (var instanceFunction in instanceFunctions)
			{
				(var parameterProperties, var parameterErrors) = IsParameterMatch(instanceFunction, function.Parameters, step, checkRequiredMembers: true);
				ParameterProperties.AddOrReplace(parameterProperties);

				if (parameterErrors.Count == 0)
				{
					step.Instruction.Function = function;
					if (instanceFunction.ReturnType != typeof(Task) && function.ReturnValues != null && function.ReturnValues.Count > 0)
					{
						var methodValueType = ValueTypeOf(instanceFunction);
						foreach (var returnValue in function.ReturnValues)
						{
							// The type the method returns; the llm's guess only when the method returns object.
							object? type = (methodValueType != null && returnValue == function.ReturnValues[0]) ? methodValueType : returnValue.Type;
							if (memoryStack != null) memoryStack.PutForBuilder(returnValue.VariableName, type);

							ReturnObjectProperties.Add(returnValue.VariableName,
								new ParameterType() { Name = returnValue.VariableName, FullTypeName = returnValue.Type });
						}
					}

					return (ParameterProperties, ReturnObjectProperties, null);
				}
				else
				{
					multipleError.Add(parameterErrors);
				}

			}
		}
		catch (Exception ex)
		{
			multipleError.Add(new ExceptionError(ex));
		}



		return (ParameterProperties, ReturnObjectProperties, (multipleError.Count > 0) ? multipleError : null);
	}

	bool IsNullableType(Type t) => Nullable.GetUnderlyingType(t) != null;

	// The build checked a parameter's type and never what was inside it. A record such as
	// TextMessage went through as {"Content": "..."}, and at run time, materialised the same way
	// the runtime does it, Level, Channel and Actor came out null and the first write out failed.
	// So the object is materialised here with the runtime's own conversion, and every member the
	// type declares as not nullable has to hold a value. Value types keep their default and are
	// not the problem; this is about reference members the type promises are never null.
	private static List<string> MissingRequiredMembers(object? value, Type type, int depth = 0)
	{
		var missing = new List<string>();
		if (value is not JObject json || depth > 3) return missing;
		if (TypeHelper.IsConsideredPrimitive(type) || TypeHelper.IsList(type) || typeof(IDictionary).IsAssignableFrom(type)) return missing;

		object? instance;
		try
		{
			instance = TypeHelper.ConvertToType(value, type);
		}
		catch
		{
			return missing;
		}
		if (instance == null) return missing;

		var nullability = new NullabilityInfoContext();
		foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
		{
			if (!property.CanRead || property.GetIndexParameters().Length > 0) continue;
			if (property.GetCustomAttributes().Any(a => a.GetType().Name == "LlmIgnoreAttribute")) continue;
			// The builder sets the Instruction of a function it is given (IGenericFunction marks it as no part of the .pr), so
			// a built .pr never holds it.
			if (property.Name == nameof(PLang.Modules.BaseBuilder.IGenericFunction.Instruction) && typeof(PLang.Modules.BaseBuilder.IGenericFunction).IsAssignableFrom(type)) continue;

			object? memberValue;
			try
			{
				memberValue = property.GetValue(instance);
			}
			catch
			{
				continue;
			}

			// A key that is present with null was written by a module that builds its own step,
			// e.g. the compiled [code] implementation, and the type's promise does not hold there.
			// The half built object is the one where the key was never written at all.
			bool written = json.TryGetValue(property.Name, StringComparison.OrdinalIgnoreCase, out var nested);
			if (memberValue == null)
			{
				if (!written && nullability.Create(property).ReadState == NullabilityState.NotNull) missing.Add(property.Name);
				continue;
			}

			if (written)
			{
				foreach (var name in MissingRequiredMembers(nested, property.PropertyType, depth + 1))
				{
					missing.Add($"{property.Name}.{name}");
				}
			}
		}
		return missing;
	}

	// A member the model left out that the type gives a default is not a decision for the model,
	// so the build writes the default in itself, and the .pr is as complete as the type would have
	// made it. TextMessage without Level, Channel and Actor becomes info, default, user. Nested
	// objects are filled the same way, RenderMessage inside RenderTemplateOptions. What remains
	// missing after this had no default, and that is what MissingRequiredMembers reports.
	private static void FillConstructorDefaults(object? value, Type type, int depth = 0)
	{
		if (value is not JObject json || depth > 3) return;
		if (TypeHelper.IsConsideredPrimitive(type) || TypeHelper.IsList(type) || typeof(IDictionary).IsAssignableFrom(type)) return;

		var constructor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault();
		if (constructor == null) return;

		foreach (var parameter in constructor.GetParameters())
		{
			if (parameter.Name == null) continue;
			if (json.TryGetValue(parameter.Name, StringComparison.OrdinalIgnoreCase, out var existing))
			{
				FillConstructorDefaults(existing, parameter.ParameterType, depth + 1);
				continue;
			}
			if (parameter.HasDefaultValue && parameter.DefaultValue != null)
			{
				json[parameter.Name] = JToken.FromObject(parameter.DefaultValue);
			}
		}
	}

	// The constructor defaults, written out so the model can fill the object in the same way the
	// type would have, e.g. Level=info, StatusCode=200, Channel=default, Actor=user.
	private static string DefaultsOf(Type type)
	{
		var constructor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault();
		if (constructor == null) return "none";

		var defaults = constructor.GetParameters()
			.Where(p => p.HasDefaultValue && p.DefaultValue != null)
			.Select(p => $"{p.Name}={p.DefaultValue}");
		var text = string.Join(", ", defaults);
		return string.IsNullOrEmpty(text) ? "none" : text;
	}

	public (Dictionary<string, ParameterType>? ParameterProperties, GroupedBuildErrors Error) IsParameterMatch(MethodInfo methodInfo, List<Parameter> parameters, GoalStep goalStep, bool checkRequiredMembers = false)
	{
		GroupedBuildErrors buildErrors = new();

		Dictionary<string, ParameterType>? parameterProperties = new();

		foreach (var buildParameter in parameters ?? [])
		{
			var typeFound = methodInfo.GetParameters().FirstOrDefault(p => p.Name.Equals(buildParameter.Name) && IsTypeMatching(p.ParameterType.FullNameNormalized(), buildParameter.Type));
			if (typeFound == null)
			{
				buildErrors.Add(new InvalidParameterError(goalStep.Instruction?.Function.Name, $"{buildParameter.Type} {buildParameter.Name} is not of the correct type.", goalStep,
					FixSuggestion: $"Make sure to format the type correctly, e.g. {typeof(string).FullNameNormalized()}, {typeof(List<string>).FullNameNormalized()}, {typeof(int?).FullNameNormalized()}"));
			}
		}
		if (buildErrors.Count > 0) return (null, buildErrors);

		foreach (var methodParameter in methodInfo.GetParameters())
		{
			try
			{

				string? parameterType = methodParameter.ParameterType.FullNameNormalized();

				// check if FullName is null, we can do much without knowing the type
				if (parameterType == null)
				{
					buildErrors.Add(new InvalidParameterError(methodInfo.Name,
						$"Parameter does not have type: {methodParameter.ParameterType}", goalStep));
					continue;
				}
				if (parameters == null)
				{
					parameters = new List<Parameter>();
				}
				var builderParameter = parameters.FirstOrDefault(x => x.Name == methodParameter.Name);

				// when builder does not provide paramater and the parameter is optional, we can stop validation
				if (builderParameter == null && (!methodParameter.HasDefaultValue || !methodParameter.IsOptional || IsNullableType(methodParameter.ParameterType)))
				{
					continue;
				}

				if (builderParameter == null && !IsNullableType(methodParameter.ParameterType) && !methodParameter.HasDefaultValue && !methodParameter.IsOptional)
				{
					buildErrors.Add(new InvalidParameterError(methodInfo.Name,
						$"{methodParameter.Name} ({parameterType}) is missing from parameters. {methodParameter.Name} is a required parameter", goalStep));

				}

				// parameter is not in build, that is ok since parameter is optional
				if (builderParameter == null) continue;

				// check if string is nullable
				if (methodParameter.ParameterType == typeof(string) && methodParameter.CustomAttributes.Count() > 0 && methodParameter.CustomAttributes.First().AttributeType.Name == "NullableAttribute" && builderParameter.Value == null)
				{
					buildErrors.Add(new InvalidParameterError(methodInfo.Name,
						$"{methodParameter.Name} ({parameterType}) is missing from parameters. {methodParameter.Name} is a required parameter", goalStep));
				}

				// lets load the type from the build, if it fails, something is not correct from LLM
				Type? builderType = TypeHelper.GetType(builderParameter.Type);
				if (builderType == null)
				{
					buildErrors.Add(new InvalidParameterError(methodInfo.Name,
						$"{builderParameter.Type} could not be loaded", goalStep,
						FixSuggestion: $"Make sure to format the type correctly, e.g. {typeof(string).FullNameNormalized()}, {typeof(List<string>).FullNameNormalized()}, {typeof(int?).FullNameNormalized()}"));
					continue;
				}


				if (builderType != methodParameter.ParameterType)
				{
					buildErrors.Add(new InvalidParameterError(methodInfo.Name,
						$"{builderParameter.Type} does not match with {methodParameter.ParameterType.FullNameNormalized()}", goalStep,
						FixSuggestion: $"Make sure to format the type correctly, e.g. {typeof(string).FullNameNormalized()}, {typeof(List<string>).FullNameNormalized()}, {typeof(int?).FullNameNormalized()}"));
					continue;
				}

				// sometimes llm does "\"this is text\"", prevent this
				if (builderParameter.Value != null && methodParameter.ParameterType == typeof(string) && builderParameter.Value.ToString().StartsWith("\"") && builderParameter.Value.ToString().EndsWith("\""))
				{
					buildErrors.Add(new InvalidParameterError(methodInfo.Name,
						$"{methodParameter.Name} is string, the property Value cannot start and end with quote(\").", goalStep));
				}
				
				// sometimes llm does "["\name\"]" as string for list and dict, it should just be ["name"]
				if (TypeHelper.IsList(builderType) && builderParameter.Value is string str && !VariableHelper.IsVariable(str))
				{
					var idx = parameters.FindIndex(x => x.Name == methodParameter.Name);
					
					parameters[idx] = builderParameter with { Value = JArray.Parse(str) };
					int i = 0;

					/*buildErrors.Add(new InvalidParameterError(methodInfo.Name,
						$"{methodParameter.Name} is string, the property Value cannot start and end with quote(\"). The type is {builderType.Name}", goalStep));*/
				} else if (builderParameter.Value is string str2 && !TypeHelper.IsConsideredPrimitive(builderType) && !VariableHelper.IsVariable(str2))
				{
					var idx = parameters.FindIndex(x => x.Name == methodParameter.Name);

					parameters[idx] = builderParameter with { Value = JObject.Parse(str2) };
				}

				// check if variable is in step, just incase LLM invents a new variable
				// The llm may give an escape written in the step, e.g. %lines.Split("\n")%, as the character itself.
				// A value RunModule hands over is in a variable the runtime named, not one the llm wrote.
				if (VariableHelper.IsVariable(builderParameter.Value) && !goalStep.Text.Contains(builderParameter.Value.ToString(), StringComparison.OrdinalIgnoreCase)
					&& !builderParameter.Value.ToString()!.StartsWith("%" + PLang.Modules.PlangModule.Program.HeldValuePrefix)
					&& !goalStep.Text.Contains(builderParameter.Value.ToString()!.Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t"), StringComparison.OrdinalIgnoreCase))
				{
					buildErrors.Add(new InvalidParameterError(methodInfo.Name,
						$"{builderParameter.Value} could not be found in step. User is not defining {builderParameter.Value} as variable. You should not make up new variables.", goalStep));
				}

				// Build time only. At run time this same match picks the method for a .pr that is
				// already on disk, and an older .pr is not made invalid by a stricter build.
				if (checkRequiredMembers) FillConstructorDefaults(builderParameter.Value, methodParameter.ParameterType);
				var missing = checkRequiredMembers ? MissingRequiredMembers(builderParameter.Value, methodParameter.ParameterType) : new List<string>();
				if (missing.Count > 0)
				{
					buildErrors.Add(new InvalidParameterError(methodInfo.Name,
						$"{methodParameter.Name} ({parameterType}) is missing required value(s): {string.Join(", ", missing)}. Every member that is not nullable must be given a value.", goalStep,
						FixSuggestion: $"Write the full object for {methodParameter.Name}. Members with a default value take that default unless the step says otherwise: {DefaultsOf(methodParameter.ParameterType)}"));
				}

				parameterProperties.Add(methodParameter.Name, new ParameterType() { Name = methodParameter.Name, FullTypeName = parameterType });

			}
			catch (Exception ex)
			{
				buildErrors.Add(new ExceptionError(ex, $"Exception validating method: {methodInfo.Name} and parameter: {methodParameter.Name}"));
			}

		}


		return (parameterProperties, buildErrors);
	}


	private List<ParameterType> GetParameterTypes(string parameterName, Type type)
	{
		List<ParameterType> objectProperties = new();


		var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

		foreach (var prop in properties)
		{
			objectProperties.Add(new ParameterType() { FullTypeName = prop.PropertyType.FullNameNormalized(), Name = prop.Name });
		}

		return objectProperties;
	}

	private bool IsTypeMatching(string methodParameterType, string buildParamType)
	{
		bool isSame = methodParameterType.Equals(buildParamType, StringComparison.OrdinalIgnoreCase);
		if (isSame) return true;

		// `int` and `int?` hold the same value, and the runtime converts to either; a step built with one of them
		// for a parameter of the other is not a step that no longer fits its module.
		return WithoutNullable(methodParameterType).Equals(WithoutNullable(buildParamType), StringComparison.OrdinalIgnoreCase);
	}

	private const string NullablePrefix = "System.Nullable`1[";

	private static string WithoutNullable(string type)
		=> type.StartsWith(NullablePrefix, StringComparison.OrdinalIgnoreCase) && type.EndsWith("]")
			? type.Substring(NullablePrefix.Length, type.Length - NullablePrefix.Length - 1)
			: type;
	private string NormalizeType(Type type)
	{
		if (type.Name.StartsWith("Nullable"))
		{
			return NormalizeType(type.GenericTypeArguments[0].FullName);
		}
		return NormalizeType(type.FullName);
	}
	private string NormalizeType(string type)
	{
		if (!type.Contains(',') && !type.Contains("`")) return type;


		var normalizedType = type;
		if (type.Contains(',')) normalizedType = type.Substring(0, type.IndexOf(','));

		if (normalizedType.Contains("[["))
		{
			normalizedType = normalizedType.Replace("`1", "").Replace("`2", "").Replace("`3", "").Replace("[[", "<") + ">";
		}

		return normalizedType;



	}

	// Reflection hands out a new ParameterInfo[] on every GetParameters() call and builds CustomAttributeData
	// objects on every CustomAttributes access. Both are fixed for a method, so they are looked up once per
	// process. The attribute is cached by the (cached, hence stable) ParameterInfo instance.
	private static readonly ConcurrentDictionary<MethodInfo, ParameterInfo[]> parametersByMethod = new();
	private static readonly ConcurrentDictionary<ParameterInfo, CustomAttributeData?> handlesVariableByParameter = new();

	private static ParameterInfo[] GetCachedParameters(MethodInfo method)
	{
		return parametersByMethod.GetOrAdd(method, static m => m.GetParameters());
	}

	private static CustomAttributeData? GetHandlesVariableAttribute(ParameterInfo parameter)
	{
		return handlesVariableByParameter.GetOrAdd(parameter, static p =>
			p.CustomAttributes.FirstOrDefault(a => a.AttributeType == typeof(HandlesVariableAttribute)));
	}

	public (Dictionary<string, object?> Parameters, IError? Error) GetParameterValues(MethodInfo method, IGenericFunction function)
	{
		long start = StepClock.Now();
		var parameters = GetCachedParameters(method);
		// Sized for the parameters: the default dictionary grows 0 -> 4 -> 8 and re-hashes on the way.
		var parameterValues = new Dictionary<string, object?>(parameters.Length);
		if (parameters.Length == 0) return (parameterValues, null);

		var step = function.Instruction.Step;
		var goal = function.Instruction.Step.Goal;
		var memoryStack = contextAccessor.Current.MemoryStack;

		foreach (var parameter in parameters)
		{
			logger.LogTrace($"         - Loading parameter in GetParameterValues {parameter.Name} - {StepClock.Ms(start)}");
			if (parameter.Name == null) continue;

			// A step built without parameters has null for them (`start scheduler` on .46): every parameter is then missing, the optional ones take their default
			var inputParameter = function.Parameters?.FirstOrDefault(p => p.Name == parameter.Name);

			if (inputParameter == null && !parameter.IsOptional && !parameter.ParameterType.Name.StartsWith("Nullable"))
			{
				throw new ParameterException($"Could not find parameter {parameter.Name}", step);
			}



			var variableValue = inputParameter?.Value;
			try
			{

				if (variableValue == null || string.IsNullOrEmpty(variableValue.ToString()))
				{
					SetEmptyParameter(parameterValues, parameter, variableValue);
					continue;
				}

				var handlesAttribute = GetHandlesVariableAttribute(parameter);
				if (handlesAttribute == null && VariableHelper.IsVariable(variableValue))
				{
					if (VariableHelper.IsSetting(variableValue.ToString()))
					{
						string key = variableValue.ToString().Replace("Settings.", "");
						string setting = settings.Get<string>(typeof(Settings), key, "", $"Settings for {key.Replace("%", "")}");
						parameterValues.Add(parameter.Name, setting);
						continue;
					}
					var ov = memoryStack.GetObjectValue(variableValue.ToString());
					if (ov != null && ov.Value != null && parameter.ParameterType == typeof(ObjectValue))
					{
						parameterValues.Add(parameter.Name, ov);
						continue;
					}
					else if (ov != null && ov.Initiated && ov.Value == null)
					{
						parameterValues.Add(parameter.Name, ov.Value);
						continue;
					}
					else if (!ov.Initiated && function.Instruction.Step.ModuleType != "PLang.Modules.ConditionalModule")
					{
						logger.LogWarning($"{variableValue} does not exist - {step.LineNumber}:{step.Text}");
					}

				}

				if (parameter.ParameterType.Name.StartsWith("Dictionary") || parameter.ParameterType.Name.StartsWith("IDictionary"))
				{
					if (parameter.ParameterType.ToString().StartsWith("System.Collections.Generic.Dictionary`2[System.String,System.Tuple`2["))
					{
						SetDictionaryWithTupleParameter(parameter, variableValue, handlesAttribute, parameterValues, memoryStack);

					}
					else
					{
						SetDictionaryParameter(parameter, variableValue, handlesAttribute, parameterValues, memoryStack);
					}
				}
				else if (parameter.ParameterType.Name.StartsWith("List") || parameter.ParameterType.Name.StartsWith("IList"))
				{
					SetListParameter(parameter, variableValue, handlesAttribute, parameterValues, memoryStack);

				}
				else if (parameter.ParameterType.IsArray)
				{
					SetArrayParameter(parameter, variableValue, handlesAttribute, parameterValues, memoryStack);
				}
				else
				{
					SetObjectParameter(parameter, variableValue, handlesAttribute, parameterValues, memoryStack);
				}
				logger.LogTrace($"         - Have parameter {parameter.Name} - {StepClock.Ms(start)}");

			}
			catch (PropertyNotFoundException) { throw; }
			catch (ArgumentException) { throw; }
			catch (AskUserError) { throw; }
			catch (Exception ex)
			{
				if (ex is InvalidOperationException)
				{
					return (parameterValues, new Error(ex.Message, StatusCode: 500, Exception: ex));
				}

				return (parameterValues, new InvalidParameterError(function.Name, $"Cannot convert '{inputParameter?.Value}' to {parameter.ParameterType} on parameter '{parameter.Name}' for method {method.Name} - value:'{variableValue}' - {ex}", step, Exception: ex));
			}

		}
		logger.LogTrace($"         - returning parameterVAlues - {StepClock.Ms(start)}");
		return (parameterValues, null);
	}


	/// <summary>
	/// A parameter of a goal call that is one whole variable holding a live value (`call goal X bot=%bot%`) gets the
	/// value itself: in the json tree it became a copy of its properties, and a copy of a process or a connection is
	/// not the process or the connection.
	/// </summary>
	private static void HandOnLiveValues(GoalToCallInfo goalToCall, JObjectPlan plan, MemoryStack memoryStack)
	{
		foreach (var entry in plan.Entries)
		{
			if (!entry.Single || entry.Path.Length != 2 || entry.Path[0] is not string property || entry.Path[1] is not string key) continue;
			if (!property.Equals(nameof(GoalToCallInfo.Parameters), StringComparison.OrdinalIgnoreCase)) continue;

			var value = memoryStack.Get(entry.Text.Trim('%'));
			if (value is IObjectValue ov) value = ov.Value;
			if (value is ILiveValue) goalToCall.Parameters[key] = value;
		}
	}

	private void SetObjectParameter(ParameterInfo parameter, object variableValue, CustomAttributeData? handlesAttribute, Dictionary<string, object?> parameterValues, MemoryStack memoryStack)
	{

		object? value = variableValue;
		if (handlesAttribute == null)
		{
			if (variableValue is JObject jobj)
			{
				// "Does it mention %Settings." was answered by serializing the whole JObject to a string on every
				// run. The JObject belongs to the shared Instruction and does not change, so it is answered once.
				var plan = JObjectPlan.Get(jobj, parameter.ParameterType);
				bool hasSettings = plan != null ? plan.HasSettings : variableValue.ToString().Contains("%Settings.");
				if (!hasSettings)
				{
					JToken newJobj;
					// No %placeholder% anywhere: nothing is written into the tree, so the copy that protects the shared
					// JObject is not needed, and ToObject builds a new object from it anyway. Not done when the target
					// type is a JToken or object, where the "object" could be the tree itself.
					if (plan != null && plan.Entries.Length == 0 && parameter.ParameterType != typeof(object) && !typeof(JToken).IsAssignableFrom(parameter.ParameterType))
					{
						newJobj = jobj;
					}
					else
					{
						// The copy stays: the placeholders are written into it, and the original is shared by every run
						// (and every user). Only the tokens with a placeholder are visited, they were found once (J1).
						newJobj = jobj.DeepClone();
						Func<string, Type?, object?> resolve = (name, targetType) =>
						{
							var value = memoryStack.Get(name);
							if (value is IObjectValue ov) return ov.Value;
							if (value is List<object> list && list.FirstOrDefault() is ObjectValue)
							{
								return list.Select(p => ((ObjectValue)p).Value);
							}

							if (targetType != null)
							{
								return TypeHelper.ConvertToType(value, targetType, variableName: name);
							}


							return value;
						};
						if (plan != null) newJobj.ResolvePlaceholders(plan, resolve);
						else newJobj.ResolvePlaceholders(parameter.ParameterType, resolve);
					}

					int b = 0;
					try
					{
						var obj = newJobj.ToObject(parameter.ParameterType);
						if (obj is GoalToCallInfo goalToCall && plan != null) HandOnLiveValues(goalToCall, plan, memoryStack);
						parameterValues.Add(parameter.Name!, obj);
					}
					catch (Exception ex)
					{
						b = 1;
					}


					if (b == 1) throw new Exception("Erro");

					
					return;
				}
			}

			value = memoryStack.LoadVariables(variableValue);
		}

		if (value != null)
		{

			if (!TypeHelper.IsRecordOrAnonymousType(value) && parameter.ParameterType != typeof(string) && parameter.ParameterType == typeof(object) && value != null && JsonHelper.IsJson(value.ToString()))
			{
				value = JsonConvert.DeserializeObject(value.ToString()!, parameter.ParameterType);
			}
			else
			{
				value = ConvertToType(value, parameter);
			}
		}
		parameterValues.Add(parameter.Name!, value);
	}



	private void SetArrayParameter(ParameterInfo parameter, object variableValue, CustomAttributeData? handlesAttribute, Dictionary<string, object?> parameterValues, MemoryStack memoryStack)
	{
		bool variableValueIsArray = variableValue.ToString().StartsWith("[");
		if (variableValue is string text)
		{
			// A single variable that already holds the array type (bytes from a conversion) is the value, not an element of one.
			if (!variableValueIsArray && memoryStack.LoadVariables(text) is { } loaded && parameter.ParameterType.IsInstanceOfType(loaded))
			{
				parameterValues.Add(parameter.Name, loaded);
				return;
			}

			variableValue = new JArray(variableValue);
			variableValueIsArray = true;
		}

		int arrayLength = variableValueIsArray ? ((JArray)variableValue).Count : 1;
		var rootElementType = parameter.ParameterType.GetElementType();
		var mainElementType = parameter.ParameterType;
		Type elementType;
		if (mainElementType.IsArray && variableValueIsArray)
		{
			var value = (handlesAttribute != null) ? variableValue : memoryStack.LoadVariables(variableValue);
			if (value is JArray array)
			{
				parameterValues.Add(parameter.Name, array.ToObject(mainElementType));
				return;
			}
			else if (value is string && JsonHelper.IsJson(value, out object strArray))
			{
				parameterValues.Add(parameter.Name, ((JToken)strArray).ToObject(mainElementType));
				return;
			}
			else if (value.GetType().IsArray)
			{
				parameterValues.Add(parameter.Name, value);
				return;
			}
			else if (value is IList loadedList && rootElementType != null)
			{
				Array typedArray = Array.CreateInstance(rootElementType, loadedList.Count);
				for (int i = 0; i < loadedList.Count; i++)
				{
					var element = loadedList[i];
					if (element != null && !rootElementType.IsInstanceOfType(element)) element = TypeHelper.ConvertToType(element, rootElementType);
					typedArray.SetValue(element, i);
				}
				parameterValues.Add(parameter.Name, typedArray);
				return;
			}

		}

		if (!variableValueIsArray)
		{
			parameterValues.Add(parameter.Name, memoryStack.LoadVariables(variableValue));
			return;
		}


		Array newArray = Array.CreateInstance(rootElementType, arrayLength);
		for (int i = 0; i < arrayLength; i++)
		{
			var tmp = (variableValueIsArray) ? ((JArray)variableValue)[i] : variableValue;

			if (handlesAttribute == null)
			{
				object? obj = memoryStack.LoadVariables(tmp);
				if (obj == null)
				{
					continue;
				}
				if (obj is IList list && list.Count > 0)
				{
					var item = list[0];
					if (item is Row row)
					{
						obj = memoryStack.LoadVariables(row.Values.FirstOrDefault());
					}
					else
					{
						throw new Exception("Why no load here?");
					}

				}

				elementType = (obj.GetType() == rootElementType) ? rootElementType : mainElementType;
				var objAsType = (obj.GetType() == elementType) ? obj : Convert.ChangeType(obj, elementType);

				newArray.SetValue(objAsType, i);
			}
		}

		parameterValues.Add(parameter.Name, newArray);
	}

	private void SetListParameter(ParameterInfo parameter, object? obj, CustomAttributeData? handlesAttribute, Dictionary<string, object?> parameterValues, MemoryStack memoryStack)
	{
		if (parameter.Name == null) return;
		string typeName = parameter.ParameterType.Name;
		if (parameter.ParameterType.GenericTypeArguments.Length > 0 && parameter.ParameterType.GenericTypeArguments[0] == typeof(ObjectValue))
		{
			List<ObjectValue> ovList = new();
			if (obj is IList varList)
			{
				foreach (var item in varList)
				{
					var ov = memoryStack.GetObjectValue(item.ToString());
					if (ov == null || !ov.Initiated) throw new ArgumentException($"{item.ToString()} has not been defined");

					ovList.Add(ov);
				}
			}
			else
			{
				var ov = memoryStack.GetObjectValue(obj.ToString());
				if (ov == null || !ov.Initiated) throw new ArgumentException($"{obj.ToString()} has not been defined");
				ovList.Add(ov);
			}
			parameterValues.Add(parameter.Name, ovList);
			return;
		}
		System.Collections.IList? list = null;

		if (obj is string variableName && VariableHelper.IsVariable(variableName))
		{
			var value = memoryStack.GetObjectValue(variableName).ValueAs(parameter.ParameterType);

			parameterValues.Add(parameter.Name, value);
			return;
		}


		object? variableValue = null;
		if (obj is JArray jArray)
		{
			list = jArray.ToObject(parameter.ParameterType) as IList;

		}
		else if (obj is JObject jObject)
		{
			list = JArray.FromObject(jObject) as System.Collections.IList;
		}
		else if (obj is IList)
		{
			list = (System.Collections.IList)obj;
		}
		else if (obj is string str)
		{
			if (JsonHelper.IsJson(str, out variableValue))
			{
				//is json object
				if (variableValue is JArray jArray2)
				{
					list = jArray2.ToObject(parameter.ParameterType) as System.Collections.IList;
				}
				else if (variableValue is JObject jObject2)
				{
					list = JArray.FromObject(jObject2) as System.Collections.IList;
				}
			}
			else if (Regex.IsMatch(str, "\\[(.*)\\]"))
			{
				Match match = Regex.Match(str, "\\[(.*)\\]");
				if (match.Success)
				{
					var items = match.Value.TrimStart('[').TrimEnd(']').Split(',');
					list = new List<object>();
					foreach (var item in items)
					{
						list.Add(item.Trim());
					}
				}
			}
		}
		else
		{
			if (parameter.ParameterType.Name.StartsWith("IList"))
			{
				list = new List<object>();
			}
			else
			{
				list = Activator.CreateInstance(parameter.ParameterType) as IList;
				if (list == null) list = new List<object>();
			}
			list.Add(obj);
		}

		if (handlesAttribute != null)
		{
			parameterValues.Add(parameter.Name, list);
			return;
		}
		if (list == null || list.Count == 0)
		{
			parameterValues.Add(parameter.Name, list);
			return;
		}
		if (list.GetType() == parameter.ParameterType)
		{
			for (int i = 0; i < list.Count; i++)
			{
				{
					var loaded = memoryStack.LoadVariables(list[i]);
					// A list of text takes a number or a boolean as its text (`terminal echo %port%` with port=8091 from `plang exec`)
					if (loaded != null && loaded is not string && parameter.ParameterType.GenericTypeArguments.Length == 1 && parameter.ParameterType.GenericTypeArguments[0] == typeof(string))
					{
						loaded = loaded is bool flag ? (flag ? "true" : "false") : Convert.ToString(loaded, System.Globalization.CultureInfo.InvariantCulture);
					}
					list[i] = loaded;
				}
			}
			parameterValues.Add(parameter.Name, list);
			return;
		}

		var instanceList = (parameter.ParameterType.Name.StartsWith("IList")) ? new List<object>() : Activator.CreateInstance(parameter.ParameterType);
		var addMethod = instanceList.GetType().GetMethod("Add");

		for (int i = 0; list != null && i < list.Count; i++)
		{
			object? objInstance = memoryStack.LoadVariables(list[i]);


			if (objInstance != null && parameter.ParameterType.GenericTypeArguments.Count() > 0 && parameter.ParameterType.GenericTypeArguments[0] == typeof(string))
			{
				addMethod.Invoke(instanceList, new object[] { objInstance.ToString() });
			}
			else
			{
				addMethod.Invoke(instanceList, new object[] { objInstance });
			}
		}

		parameterValues.Add(parameter.Name, instanceList);
	}

	private Dictionary<string, object?> MapJArray(JArray jArray, Type paramType)
	{
		return jArray.ToObject<List<JObject>>()
					.ToDictionary(
					jobj => jobj.Properties().First().Value.ToString(),
					jobj => TypeHelper.ConvertToType(jobj.Properties().Skip(1).FirstOrDefault()?.Value, paramType)
					);
	}
	private IDictionary MapJObject(JObject jObject, Type paramType)
	{
		var valueType = paramType.GetGenericArguments()[1];
		var dictType = typeof(Dictionary<,>).MakeGenericType(typeof(string), valueType);
		var method = typeof(JToken)
			.GetMethods()
			.First(m => m.Name == "ToObject" && m.IsGenericMethod && m.GetParameters().Length == 0);

		var genericMethod = method.MakeGenericMethod(dictType);
		var typedDict = genericMethod.Invoke(jObject, null);
		return typedDict as IDictionary;


		//return jObject.ToObject<Dictionary<string, object?>>();
	}


	private void SetDictionaryWithTupleParameter(ParameterInfo parameter, object variableValue, CustomAttributeData? handlesAttribute, Dictionary<string, object?> parameterValues, MemoryStack memoryStack)
	{
		Dictionary<string, Tuple<object?, object?>?>? dict = null;
		if (VariableHelper.IsVariable(variableValue))
		{
			var obj = memoryStack.LoadVariables(variableValue);
			if (obj is JArray jArray)
			{
				foreach (JObject jobject in jArray)
				{
					dict = jobject.ToObject<Dictionary<string, Tuple<object?, object?>?>>();
				}
			}
			else if (obj is JObject jObject)
			{
				dict = jObject.ToObject<Dictionary<string, Tuple<object?, object?>?>>();
			}
			else
			{
				dict = obj as Dictionary<string, Tuple<object?, object?>?>;
			}
		}
		else
		{
			if (variableValue is JArray array)
			{
				throw new NotImplementedException("Need to implement this");
			}
			else if (variableValue is JObject jobject)
			{
				/*try
				{
					dict = jobject.ToObject<Dictionary<string, Tuple<object?, object?>?>>();
				}
				catch (Exception)
				{*/
				var itemWithList = jobject.ToObject<Dictionary<string, List<object?>?>>();
				//if (itemWithList == null) throw;

				dict = new();
				foreach (var item in itemWithList)
				{
					if (item.Value == null) continue;

					if (item.Value.Count > 1)
					{
						dict.Add(item.Key, new Tuple<object?, object?>(item.Value[0], item.Value[1]));
					}
					else if (item.Value.Count > 0)
					{
						dict.Add(item.Key, new Tuple<object?, object?>(item.Value[0], null));
					}
				}
				//}
			}
			else if (JsonHelper.IsJson(variableValue, out object? obj))
			{
				if (obj is JArray array2)
				{
					throw new NotImplementedException("Need to implement this");
				}
				else if (obj is JObject jobj)
				{
					dict = jobj.ToObject<Dictionary<string, Tuple<object?, object?>?>>();
				}
			}
		}
		if (dict == null) dict = new();

		if (handlesAttribute != null)
		{
			parameterValues.Add(parameter.Name, dict);
			return;
		}

		foreach (var item in dict)
		{
			dict[item.Key] = new Tuple<object?, object?>(memoryStack.LoadVariables(item.Value?.Item1), memoryStack.LoadVariables(item.Value?.Item2));
		}
		parameterValues.Add(parameter.Name, dict);

	}

	private void SetDictionaryParameter(ParameterInfo parameter, object variableValue, CustomAttributeData? handlesAttribute, Dictionary<string, object?> parameterValues, MemoryStack memoryStack)
	{
		IDictionary? dict = null;
		if (VariableHelper.IsVariable(variableValue))
		{
			var obj = memoryStack.LoadVariables(variableValue);
			if (obj is JArray jArray)
			{
				dict = MapJArray(jArray, parameter.ParameterType);
			}
			else if (obj is JObject jObject)
			{
				dict = MapJObject(jObject, parameter.ParameterType);
			}
			else
			{
				dict = obj as Dictionary<string, object?>;
				if (dict == null && obj is string strJson && JsonHelper.LookAsJsonScheme(strJson))
				{
					try
					{
						dict = JObject.Parse(strJson).ToDictionary();
					}
					catch { }
				}
				if (dict == null && variableValue is string str)
				{
					dict = GetInstanceOfDictionaryTyped(parameter.ParameterType);
					dict.Add(str.Replace("%", ""), obj);
				}
			}
		}
		else
		{
			if (variableValue is JArray array)
			{
				dict = MapJArray(array, parameter.ParameterType);
			}
			else if (variableValue is JObject jobject)
			{
				dict = MapJObject(jobject, parameter.ParameterType);
			}
			else if (JsonHelper.IsJson(variableValue, out object? obj))
			{
				if (obj is JArray array2)
				{
					dict = MapJArray(array2, parameter.ParameterType);
				}
				else if (obj is JObject jobj)
				{
					dict = MapJObject(jobj, parameter.ParameterType);
				}
			}
		}
		if (dict == null) dict = GetInstanceOfDictionaryTyped(parameter.ParameterType);

		// A dictionary read from a %variable% holds values, not step text: a value such as "hello %Settings.ApiKey%"
		// (from a web page, an email, a file) stays as it is. Only a dictionary written in the step has its variables loaded.
		if (handlesAttribute != null || VariableHelper.IsVariable(variableValue))
		{
			parameterValues.Add(parameter.Name, dict);
			return;
		}

		foreach (DictionaryEntry item in dict)
		{
			dict[item.Key] = memoryStack.LoadVariables(item.Value);
		}
		parameterValues.Add(parameter.Name, dict);
	}

	private IDictionary? GetInstanceOfDictionaryTyped(Type paramType)
	{

		var valueType = paramType.GetGenericArguments()[1];
		var dictType = typeof(Dictionary<,>).MakeGenericType(typeof(string), valueType);
		var dictInstance = Activator.CreateInstance(dictType);
		return dictInstance as IDictionary;
	}

	private static void SetEmptyParameter(Dictionary<string, object?> parameterValues, ParameterInfo parameter, object? variableValue)
	{
		if (variableValue != null && parameter.ParameterType == typeof(string))
		{
			parameterValues.Add(parameter.Name, variableValue);
		}
		else if (parameter.HasDefaultValue)
		{
			parameterValues.Add(parameter.Name, parameter.DefaultValue);
		}
		else
		{
			if (parameter.CustomAttributes.FirstOrDefault(p => p.AttributeType.Name == "NullableAttribute") != null || parameter.ParameterType.Name.StartsWith("Nullable"))
			{
				parameterValues.Add(parameter.Name, null);
			}
			else
			{
				parameterValues.Add(parameter.Name, null);
			}
		}
	}

	private object? ConvertToType(object? value, ParameterInfo parameterInfo)
	{
		return TypeHelper.ConvertToType(value, parameterInfo.ParameterType);
		/*
		if (value == null) return null;
		if (value is JObject jobj && parameterInfo.ParameterType == typeof(GoalToCallInfo))
		{
			int i = 0;
			var o  = jobj.ToObject<GoalToCallInfo>();
		}

		var targetType = parameterInfo.ParameterType;
		if (targetType.Name == "String" && (value is JObject || value is JArray || value is JToken || value is JProperty))
		{
			return value.ToString();
		}

		if (targetType == null)
			throw new ArgumentNullException(nameof(targetType));

		if (value == null)
			return null;

		if (targetType.IsInstanceOfType(value))
			return value;

		try
		{
			if (targetType.Name.StartsWith("Nullable"))
			{
				targetType = targetType.GenericTypeArguments[0];
			}

			var parseMethod = targetType.GetMethod("Parse", new[] { typeof(string) });
			if (parseMethod != null)
			{
				return parseMethod.Invoke(null, new object[] { value.ToString() });
			}
			if (targetType.Name == "XmlDocument")
			{
				XmlDocument doc = new XmlDocument();
				doc.LoadXml(value.ToString());
				return doc;
			}

		}
		catch { }

		try
		{
			if (value is JToken token)
			{
				var jsonSerializer = new JsonSerializer()
				{
					NullValueHandling = NullValueHandling.Ignore,
					DefaultValueHandling = DefaultValueHandling.Populate,
				};
				return token.ToObject(targetType, jsonSerializer);
			}

			return Convert.ChangeType(value, targetType);
		}
		catch (Exception ex)
		{
			try
			{
				var jsonSerializer = new JsonSerializerSettings()
				{
					NullValueHandling = NullValueHandling.Ignore,
					DefaultValueHandling = DefaultValueHandling.Populate,
				};

				var json = JsonConvert.SerializeObject(value);
				return JsonConvert.DeserializeObject(json, targetType, jsonSerializer);
			}
			catch { 
				if (targetType.Name == "String")
				{
					return StringHelper.ConvertToString(value);
				}
				return parameterInfo.DefaultValue;
			}

		}*/
	}
}

