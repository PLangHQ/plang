
using LightInject;
using Microsoft.IdentityModel.Tokens;
using NBitcoin;
using Nethereum.Model;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NSec.Cryptography;
using PLang.Attributes;
using PLang.Building.Model;
using PLang.Errors;
using PLang.Events;
using PLang.Events.Types;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Models;
using PLang.Models.ObjectValueExtractors;
using PLang.Modules.DbModule;
using PLang.Services.SettingsService;
using PLang.Utils;
using PLang.Utils.JsonConverters;
using Sprache;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Specialized;
using System.Data;
using System.Diagnostics;
using System.Dynamic;
using System.Globalization;
using System.Reactive.Joins;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static PLang.Utils.VariableHelper;

namespace PLang.Runtime
{
	public class MemoryStackPrimativeException : Exception
	{
		public MemoryStackPrimativeException(string message) : base(message) { }
	}
	public class MemoryStackPathNotFoundException : Exception
	{
		public MemoryStackPathNotFoundException(string message) : base(message) { }
	}

	public record VariableEvent(string EventType, GoalToCallInfo GoalToCall, bool WaitForResponse = true, int DelayWhenNotWaitingInMilliseconds = 50, string? Hash = null)
	{
		public string Id { get { return $"{EventType}_Variable_{GoalToCall.Name}"; } }
		public Goal Goal { get; set; }
		public GoalStep Step { get; set; }
	};

	public interface IMemoryStackAccessor
	{
		MemoryStack Current { get; set; }
	}

	public class MemoryStackAccessor : IMemoryStackAccessor
	{
		private static AsyncLocal<MemoryStack> _current = new AsyncLocal<MemoryStack>();

		public MemoryStack Current
		{
			get => _current.Value;
			set => _current.Value = value;
		}
	}


	public class MemoryStack
	{
		ConcurrentDictionary<string, ObjectValue> variables = new ConcurrentDictionary<string, ObjectValue>();
		private readonly IPseudoRuntime pseudoRuntime;
		private readonly IEngine engine;
		private readonly ISettings settings;
		private readonly VariableHelper variableHelper;
		private readonly IPLangContextAccessor contextAccessor;
		//private PLangContext context;

		public MemoryStack Clone(IEngine engine)
		{
			ConcurrentDictionary<string, ObjectValue> newVariables = new ConcurrentDictionary<string, ObjectValue>(variables);
			var newMemoryStack = new MemoryStack(pseudoRuntime, engine, settings, variableHelper, contextAccessor);
			newMemoryStack.variables = newVariables;
			return newMemoryStack;
		}

		public Goal Goal { get; set; }

		/// <summary>Number of variables held, system variables (Now, GUID, ...) included.</summary>
		public int VariableCount => variables.Count;
		/*public PLangContext Context
		{
			get { return contextAccessor.Current; }
		}*/

		public static MemoryStack New(IServiceContainer container, IEngine engine)
		{
			return new MemoryStack(container.GetInstance<IPseudoRuntime>(), engine, container.GetInstance<ISettings>(), container.GetInstance<VariableHelper>(), container.GetInstance<IPLangContextAccessor>());
		}

		/// <summary>The %!app.name% variables are written as `name` here: they live as long as the app.</summary>
		public const string AppVariable = "!app";
		public const string EnvVariable = "!env";

		/// <summary>
		/// True for the memory stack of the app's variables (%!app.name%, held by the root engine). The app owns a value
		/// written here, not the goal that wrote it, and a new value for a variable closes the one it replaces.
		/// </summary>
		private bool isApp;

		public static MemoryStack NewApp(IServiceContainer container, IEngine engine)
		{
			var memoryStack = New(container, engine);
			memoryStack.isApp = true;
			return memoryStack;
		}

		public MemoryStack(IPseudoRuntime pseudoRuntime, IEngine engine, ISettings settings, VariableHelper variableHelper, IPLangContextAccessor contextAccessor)
		{
			this.pseudoRuntime = pseudoRuntime;
			this.engine = engine;
			this.settings = settings;
			this.variableHelper = variableHelper;
			this.contextAccessor = contextAccessor;
			Put(new DynamicObjectValue("Now", () => { return SystemTime.Now(); }, typeof(DateTime), isSystemVariable: true));
			Put(new DynamicObjectValue("NowUtc", () => { return SystemTime.UtcNow(); }, typeof(DateTime), isSystemVariable: true));

			Put(new DynamicObjectValue(ReservedKeywords.MemoryStack, () =>
			{
				return GetMemoryStackJson();
			}, typeof(Dictionary<string, ObjectValue>), isSystemVariable: true));
			Put(new DynamicObjectValue(ReservedKeywords.GUID, () => { return Guid.NewGuid(); }, typeof(Guid), isSystemVariable: true));
			Put(new DynamicObjectValue("!Callstack", () => {
				return contextAccessor.Current.CallStack.ToSerializable(); 
			}, typeof(SerializableCallStack), isSystemVariable: true));
			
		}

		public IOrderedEnumerable<ObjectValue> GetMemoryStack()
		{
			//remove memorystack from variables before returning it to prevent circular reference.
			var vars = variables.Where(p => !p.Key.Equals(ReservedKeywords.MemoryStack, StringComparison.OrdinalIgnoreCase) && !p.Key.Equals(ReservedKeywords.MemoryStack + "Json", StringComparison.OrdinalIgnoreCase))
				.Select(p => p.Value).OrderByDescending(p => p.Updated).ThenBy(p => p.Name);
			return vars;
		}
		private void HandleSerializationError(object? sender, Newtonsoft.Json.Serialization.ErrorEventArgs e)
		{
			e.ErrorContext.Handled = true;
		}
		public string GetMemoryStackJson()
		{
			try
			{
				var ms = GetMemoryStack();

				List<string> varsInStep = new();
				var @event = contextAccessor.Current.Event;

				if (@event != null && @event.SourceStep != null)
				{
					varsInStep = VariableHelper.GetVariablesInText(@event.SourceStep.Text);
				}



				var customSettings = new JsonSerializerSettings
				{
					ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
					MaxDepth = 5,
					Error = HandleSerializationError,
					Converters = new List<JsonConverter>(),
					NullValueHandling = NullValueHandling.Include,
					Formatting = Formatting.None
				};

				// javascript cannot handle long variables, so we convert it to string
				customSettings.Converters.Add(new LongAsStringConverter());
				// goals/steps carry the whole goal graph (steps, llm requests, back-refs);
				// stub them so %!memoryStack% stays small on error.
				customSettings.Converters.Add(new PLang.Utils.JsonConverters.GoalStubConverter());

				var copyMs = ms.Where(p => !p.Name.StartsWith("!")).ToList();

				// when there is variable in step, lets reorder the memorystack to put 
				// used variable at the top and notify use if variable is empty.
				// This modifies the memory stack, so we need a new instance of it
				// "simples" way to close it to serialize to json and back, not the fastest.
				var json = JsonConvert.SerializeObject(copyMs, customSettings);
				// Tolerate members that can't be reconstructed (e.g. ObjectValue.Type is a
				// System.Type whose name won't resolve for anonymous / dynamic [code] types).
				// Without this the whole deserialize throws and the entire memoryStack is lost.
				var deserializeSettings = new JsonSerializerSettings
				{
					Error = HandleSerializationError,
					MaxDepth = 64,
					Converters = new List<JsonConverter> { new PLang.Utils.JsonConverters.SafeTypeJsonConverter() }
				};
				var newMs = JsonConvert.DeserializeObject<List<ObjectValue>>(json, deserializeSettings);

				for (int i = 0; i < newMs.Count; i++)
				{
					// newMs is the deserialized COPY (values are JTokens), never the live
					// variables, so capping here can't affect runtime data. Cap nested arrays
					// so one huge value (e.g. a VitalSource product with ~2000 prices) can't
					// bloat the error-log memoryStack to megabytes.
					if (newMs[i].Value is JToken token)
					{
						CapArrayItems(token, 50);
					}
					else if (newMs[i].Value is IList list && list.Count > 50)
					{
						newMs[i].Value = list.Cast<object>().Take(50).ToList();
					}
					else if (newMs[i].Value is IDictionary dict && dict.Count > 50)
					{
						newMs[i].Value = dict.Cast<object>().Take(50).ToList();
					}
					newMs[i].Order += varsInStep.Count;
					copyMs[i].Order += varsInStep.Count;
				}

				for (int i = 0; i < varsInStep.Count; i++)
				{
					//prevent endless loop
					if (varsInStep[i].Equals("%!memorystack%", StringComparison.OrdinalIgnoreCase)) continue;

					var ov = this.GetObjectValue(varsInStep[i]);

					if (!ov.Initiated)
					{
						ov = new ObjectValue(varsInStep[i], $"{varsInStep[i]} is not initiated");
					}
					ov.Order = i;
					var index = copyMs.FindIndex(p => p.PathAsVariable == ov.PathAsVariable);
					if (index != -1)
					{
						newMs[index] = ov;
					}
					else
					{
						var newObjectValue = new ObjectValue(ov.PathAsVariable.Replace("%", ""), ov.Value, ov.Type, ov.Parent, ov.Initiated, ov.Properties, ov.IsProperty, ov.IsSystemVariable);
						newMs.Add(newObjectValue);
					}

				}
				newMs = newMs.OrderBy(p => p.Order).ToList();
				return JsonConvert.SerializeObject(newMs, customSettings);

			}
			catch (Exception ex)
			{
				int i = 0;
				List<ObjectValue> ovs = new();
				var ov = new ObjectValue("Error", "Could not serialize memory stack: " + ex.Message);
				ovs.Add(ov);

				return JsonConvert.SerializeObject(ovs);
			}
		}

		// Recursively cap arrays in a deserialized (copy) JToken so the error-log
		// memoryStack stays small. Operates only on the copy passed in — never on the
		// live variables — so runtime data access is unaffected. Each trimmed array keeps
		// its first `max` items plus a marker noting how many were dropped.
		private static void CapArrayItems(JToken token, int max)
		{
			if (token is JArray arr)
			{
				if (arr.Count > max)
				{
					int removed = arr.Count - max;
					while (arr.Count > max) arr.RemoveAt(arr.Count - 1);
					arr.Add(new JValue($"…({removed} more items)"));
				}
				foreach (var child in arr) CapArrayItems(child, max);
			}
			else if (token is JObject obj)
			{
				foreach (var prop in obj.Properties()) CapArrayItems(prop.Value, max);
			}
		}


		public List<ObjectValue> GetVariablesWithEvent(string eventName)
		{

			var items = variables.Where(p => p.Value.Events.FirstOrDefault(p => p.EventType == eventName) != null).ToList();
			List<ObjectValue> values = new();
			foreach (var item in items)
			{
				values.Add(item.Value);
			}
			return values;
		}

		public record MathPlan(string VariableName, char @Operator, object Operand)
		{
			public ObjectValue Execute(ObjectValue objectValue)
			{
				if (!objectValue.Initiated)
				{
					objectValue = new ObjectValue(objectValue.Name, Activator.CreateInstance(Operand.GetType()), Operand.GetType(), null);
				}

				object currentValue = objectValue.Value;
				if (currentValue is string)
				{
					if (!long.TryParse(objectValue.Value.ToString(), out long tmp))
					{
						if (decimal.TryParse(objectValue.Value.ToString(), out decimal tmp2))
						{
							currentValue = tmp2;
						}
					}
					else
					{
						currentValue = tmp;
					}
				}
				if (currentValue is not int and not long && currentValue is not double and not float && currentValue is not decimal)
				{
					return objectValue;
				}

				if (Operand is int or long)
				{
					var value = Convert.ToInt64(currentValue);
					var oper = Convert.ToInt64(Operand);
					objectValue.Value = Operator switch
					{
						'+' => value + oper,
						'-' => value - oper,
						'*' => value * oper,
						'/' => value / oper,
						'^' => Math.Pow(value, oper),
						_ => throw new InvalidOperationException($"Unknown operator ({Operator})")
					};
				}
				else if (Operand is decimal)
				{
					var value = Convert.ToDecimal(currentValue);
					var oper = Convert.ToDecimal(Operand);
					objectValue.Value = Operator switch
					{
						'+' => value + oper,
						'-' => value - oper,
						'*' => value * oper,
						'/' => value / oper,
						'^' => Math.Pow(Convert.ToDouble(currentValue), Convert.ToDouble(Operand)),
						_ => throw new InvalidOperationException($"Unknown operator ({Operator})")
					};
				}
				else if (Operand is double or float)
				{

					var value = Convert.ToDouble(currentValue);
					var oper = Convert.ToDouble(Operand);
					objectValue.Value = Operator switch
					{
						'+' => value + oper,
						'-' => value - oper,
						'*' => value * oper,
						'/' => value / oper,
						'^' => Math.Pow(value, oper),
						_ => throw new InvalidOperationException($"Unknown operator ({Operator})")
					};
				}
				return objectValue;
			}
		};
		public record VariableExecutionPlan(string VariableName, ObjectValue ObjectValue, List<string> Calls, int Index = 0, string? JsonPath = null, MathPlan? MathPlan = null, object? Target = null)
		{
			public ObjectValue ObjectValue { get; set; } = ObjectValue;
		};

		public T? Get<T>(string key, bool staticVariable = false)
		{
			var obj = Get(key, staticVariable);
			if (obj == null) return default(T);
			if (obj is T value) return value;
			// A number is stored as the type it was set with (`set %i% = 1` is a long), so it is converted to the
			// numeric type asked for, e.g. an index %list[i]% read as int.
			if (obj is IConvertible && IsNumeric(obj.GetType()) && IsNumeric(typeof(T)))
			{
				var target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
				return (T?)Convert.ChangeType(obj, target, System.Globalization.CultureInfo.InvariantCulture);
			}
			return (T?)obj;
		}

		private static bool IsNumeric(Type type)
		{
			type = Nullable.GetUnderlyingType(type) ?? type;
			return type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte)
				|| type == typeof(uint) || type == typeof(ulong) || type == typeof(ushort) || type == typeof(sbyte)
				|| type == typeof(double) || type == typeof(float) || type == typeof(decimal);
		}

		public object? Get(string key, Type type, bool staticVariable = false)
		{
			var obj = Get(key, staticVariable);
			return ConvertToType(obj, key, type);
		}
		public object? Get(string? key, bool staticVariable = false, object? defaultValue = null)
		{
			var ov = GetObjectValue(key);

			object? obj = ov.Value;
			if (defaultValue != null && !ov.Initiated || obj == null) return defaultValue;
			if (obj is JValue jValue) return jValue.Value;

			return obj;
		}


		public ObjectValue GetObjectValue(string variableName, bool initiate = false)
		{
			if (variableName == null) return ObjectValue.Nullable(variableName, initiate);

			var keyPath = GetKeyPath(variableName);
			if (keyPath.VariableName.Equals(AppVariable, StringComparison.OrdinalIgnoreCase)) return GetFromApp(keyPath, initiate);
			if (keyPath.VariableName.Equals(EnvVariable, StringComparison.OrdinalIgnoreCase)) return GetFromEnvironment(keyPath, initiate);

			var objectValue = GetFromVariables(keyPath);
			if (objectValue != null) return objectValue;

			objectValue = GetFromGoal(keyPath);
			if (objectValue != null) return objectValue;

			objectValue = GetFromContext(keyPath);
			if (objectValue != null) return objectValue;

			if (keyPath.VariableName.Equals("Settings", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(keyPath.Path))
			{
				return GetSetting(variableName);
			}

			if (string.IsNullOrEmpty(keyPath.Path))
			{
				return ObjectValue.Nullable(keyPath.VariableName, initiate);
			}
			else
			{
				return GetNullObjectValueByKeyPath(keyPath);
			}


		}

		/// <summary>%!app.bot% is `bot` in the app's memory stack; %!app% alone is all of them.</summary>
		private ObjectValue GetFromApp(KeyPath keyPath, bool initiate)
		{
			var app = engine.AppMemoryStack;
			var path = keyPath.Path?.TrimStart('.');
			if (string.IsNullOrEmpty(path))
			{
				var all = app.GetMemoryStack().Where(p => !p.IsSystemVariable).ToDictionary(p => p.Name, p => p.Value);
				return new ObjectValue(keyPath.VariableName, all);
			}

			int end = path.IndexOfAny(['.', '[', '!']);
			string name = end < 0 ? path : path[..end];
			var variable = app.GetObjectValue(name, initiate);
			if (!variable.Initiated) return ObjectValue.Nullable(keyPath.FullPath, initiate);

			// Named %!app.name%, so its path, and the path of a member read through it, is the one written in the step.
			var ov = new ObjectValue(keyPath.VariableName + "." + name, variable.Value, properties: variable.Properties);
			if (end < 0) return ov;
			return ov.GetObjectValue(path[end..].TrimStart('.'), memoryStack: this);
		}

		/// <summary>
		/// %!env.NAME% is the environment variable NAME, matched without regard to case. One that is not set is empty. A
		/// value that is json is read like any variable, so %!env.NAME.member% reaches into it. A value can be a key, so
		/// it, and every text in it, is hidden wherever an error, the log or an llm request would show it.
		/// </summary>
		private ObjectValue GetFromEnvironment(KeyPath keyPath, bool initiate)
		{
			var path = keyPath.Path?.TrimStart('.');
			if (string.IsNullOrEmpty(path)) return ObjectValue.Nullable(keyPath.FullPath, initiate);

			int end = path.IndexOfAny(['.', '[', '!']);
			string name = end < 0 ? path : path[..end];
			var text = ReadEnvironmentVariable(name);
			if (string.IsNullOrEmpty(text)) return ObjectValue.Nullable(keyPath.FullPath, initiate);

			object value = text;
			SensitiveValues.AddSecret(text);
			if (JsonHelper.IsJson(text))
			{
				var token = JToken.Parse(text);
				foreach (var leaf in token.SelectTokens("$..*").OfType<JValue>().Where(p => p.Type == JTokenType.String))
				{
					SensitiveValues.AddSecret(leaf.Value?.ToString());
				}
				value = token;
			}

			var ov = new ObjectValue(keyPath.VariableName + "." + name, value);
			if (end < 0) return ov;
			return ov.GetObjectValue(path[end..].TrimStart('.'), memoryStack: this);
		}

		private static string? ReadEnvironmentVariable(string name)
		{
			var value = Environment.GetEnvironmentVariable(name);
			if (value != null) return value;

			foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
			{
				if (string.Equals(entry.Key.ToString(), name, StringComparison.OrdinalIgnoreCase)) return entry.Value?.ToString();
			}
			return null;
		}

		// %Settings.Token%project%% and %!app.%name%% : a setting or an app variable with a variable in its name.
		private static readonly Regex ComposedNameRegex = new(
			@"%(?<root>Settings\.|!app\.)(?<before>[\p{L}\p{N}_-]*)%(?<variable>[\p{L}_!][\w.!]*)%(?<after>[\p{L}\p{N}_-]*)(?<member>(?:\.\w+|\[\d+\])*)%",
			RegexOptions.IgnoreCase | RegexOptions.Compiled);

		/// <summary>
		/// `%Settings.Token%project%%` with %project% "Finland" is %Settings.TokenFinland%, and `%!app.%name%%` with %name%
		/// "writer" is %!app.writer%: the setting or app variable is picked by name. The variable may only hold what a name
		/// is made of, so its value cannot reach outside the name.
		/// </summary>
		public string ComposeNames(string text)
		{
			return ComposedNameRegex.Replace(text, match =>
			{
				var isSetting = match.Groups["root"].Value.StartsWith("Settings", StringComparison.OrdinalIgnoreCase);
				var variable = match.Groups["variable"].Value;
				var value = Get("%" + variable + "%")?.ToString();
				if (string.IsNullOrEmpty(value) || !Regex.IsMatch(value, isSetting ? @"^[A-Za-z0-9_]+$" : @"^[\p{L}\p{N}_-]+$"))
				{
					var kind = isSetting ? "setting" : "variable";
					throw new ArgumentException($"%{variable}% must hold a {kind} name part (letters, digits, _) for {match.Value}; it holds \"{value}\"");
				}
				return "%" + match.Groups["root"].Value + match.Groups["before"].Value + value + match.Groups["after"].Value + match.Groups["member"].Value + "%";
			});
		}

		/// <summary>The name a step writes to, as `write to %!app.%name%%` or `write to !app.%name%`, composed.</summary>
		public string ComposeName(string name)
		{
			if (string.IsNullOrEmpty(name) || !name.Contains('%')) return name;
			if (name.Length > 1 && name.StartsWith('%') && name.EndsWith('%')) return ComposeNames(name);
			return ComposeNames("%" + name + "%").Trim('%');
		}

		/// <summary>True for %!env.NAME%, which can be read and never written.</summary>
		public static bool IsEnvironmentVariable(string key) => key.StartsWith(EnvVariable + ".", StringComparison.OrdinalIgnoreCase);

		/// <summary>The name in the app's memory stack that a write to %!app.name% goes to, or null when it is not one.</summary>
		public static string? AppVariableName(string key)
		{
			if (!key.StartsWith(AppVariable + ".", StringComparison.OrdinalIgnoreCase)) return null;
			return key[(AppVariable.Length + 1)..];
		}

		private ObjectValue GetNullObjectValueByKeyPath(KeyPath keyPath)
		{
			var topObject = ObjectValue.Nullable(keyPath.VariableName);
			string[] parts = keyPath.Path.Split('.', StringSplitOptions.RemoveEmptyEntries);
			if (parts.Length == 0) return topObject;

			ObjectValue lastObject = null;
			foreach (var part in parts)
			{
				lastObject = new ObjectValue(part, null, parent: (lastObject == null) ? topObject : lastObject, Initiated: false);

			}
			return lastObject;


		}

		private ObjectValue? GetFromContext(KeyPath keyPath)
		{
			var context = contextAccessor.Current;
			if (context == null) return null;

			var predefined = GetPredefined(keyPath);
			if (predefined != null) return predefined;

			var contextObject = context.Items.FirstOrDefault(p => p.Key.Equals(keyPath.VariableName, StringComparison.OrdinalIgnoreCase));
			if (contextObject.Key == null) return null;

			var dict = contextObject.Value as Dictionary<string, object>;
			if (dict != null && keyPath.Path != null)
			{
				if (dict.TryGetValue(keyPath.Path.TrimStart('.'), out object? value))
				{
					return new ObjectValue(keyPath.VariableName, value);
				}
				else
				{
					return ObjectValue.Nullable(keyPath.FullPath);
				}
			}

			var type = (contextObject.Value != null) ? contextObject.Value.GetType() : typeof(Nullable);
			return new ObjectValue(keyPath.VariableName, contextObject.Value, type, null, true);
		}

		private static readonly string[] PredefinedNames = ["identity", ReservedKeywords.MyIdentity];

		/// <summary>The variables that answer with a value of the call itself, whatever else is stored under the name.</summary>
		public static bool IsPredefined(string name) => PredefinedNames.Any(p => p.Equals(name, StringComparison.OrdinalIgnoreCase));

		private ObjectValue? GetPredefined(KeyPath keyPath)
		{
			var context = contextAccessor.Current;

			object? value;
			if (keyPath.VariableName.Equals("identity", StringComparison.OrdinalIgnoreCase)) value = RunOrigin.Identity(context, MyIdentity);
			// %!signature% is the signature of the call. Without a signed call it is what was stored under the name.
			else if (keyPath.VariableName.Equals(ReservedKeywords.Signature, StringComparison.OrdinalIgnoreCase) && context.SignedMessage != null) value = context.SignedMessage;
			// The app's own identity as the public key text it signs with, the same form %Identity% has for a caller,
			// so `%Identity% == %MyIdentity%` compares directly. `get my identity` gives the whole identity.
			else if (keyPath.VariableName.Equals(ReservedKeywords.MyIdentity, StringComparison.OrdinalIgnoreCase)) value = MyIdentity();
			else return null;

			var ov = new ObjectValue(keyPath.VariableName, value);
			if (value == null || string.IsNullOrEmpty(keyPath.Path)) return ov;
			return ov.GetObjectValue(keyPath.Path.TrimStart('.'), memoryStack: this);
		}

		private string? MyIdentity() => engine.Container.GetInstance<IPLangIdentityService>().GetCurrentIdentity().Identifier;

		private ObjectValue? GetFromGoal(KeyPath keyPath)
		{
			if (Goal == null) return null;

			var context = contextAccessor.Current;
			var obj = context.GetVariable(keyPath.VariableName);
			if (obj == null) return null;

			var ov = new ObjectValue(keyPath.VariableName, obj, obj.GetType(), null, true);
			if (string.IsNullOrEmpty(keyPath.Path)) return ov;

			var newObj = ov.GetObjectValue(keyPath.Path.TrimStart('.'), memoryStack: this);
			return newObj;
		}
		public record KeyPath(string VariableName, string FullPath, string? Path = null, string Type = ".");
		public KeyPath? GetKeyPath(string variableName)
		{
			variableName = Clean(variableName);
			if (string.IsNullOrEmpty(variableName)) { return null; }

			string fullPath = variableName;
			string key = variableName.ToLower();
			string? path = null;
			string type = ".";

			int i = 0;
			while (i < variableName.Length && (char.IsLetterOrDigit(variableName[i]) || variableName[i] == '_' || (i == 0 && variableName[i] == '!') || variableName[i] == ' '))
				i++;

			KeyPath keyPath;
			if (i >= 0 && i != variableName.Length)
			{
				keyPath = new KeyPath(variableName[..i], variableName, variableName[i..], variableName[i].ToString());
			}
			else
			{
				keyPath = new KeyPath(variableName, variableName, null, type);
			}

			if (string.IsNullOrEmpty(keyPath.VariableName))
			{
				throw new Exception($"Variable name({fullPath} is null on keyPath. ");
			}
			return keyPath;
		}
		private ObjectValue? GetFromVariables(KeyPath keyPath)
		{
			KeyValuePair<string, ObjectValue> variable = variables.FirstOrDefault(p => p.Value.IsName(keyPath.VariableName));
			if (variable.Key == null) return null;

			// return the variable, e.g. %user%
			if (keyPath.Path == null) return variable.Value;

			// return the property of variable, e.g. %user!properties%
			if (keyPath.Type == "!2")
			{
				if (keyPath.Path.Equals("properties", StringComparison.OrdinalIgnoreCase))
				{
					return new ObjectValue(keyPath.Path, variable.Value.Properties, parent: variable.Value, isProperty: true);
				}

				if (!keyPath.Path.Contains("."))
				{
					var objectValue2 = variable.Value.Properties.FirstOrDefault(p => p.IsName(keyPath.Path.TrimStart('!'))) ?? ObjectValue.Nullable(keyPath.FullPath);

					return objectValue2;
				}

				var keyPath2 = GetKeyPath(keyPath.Path);
				if (keyPath2 == null) return ObjectValue.Nullable(keyPath.FullPath);

				var objectValue = variable.Value.Properties.FirstOrDefault(p => p.IsName(keyPath2.VariableName.TrimStart('!'))) ?? ObjectValue.Nullable(keyPath.FullPath);
				var value = objectValue.GetObjectValue(keyPath2.Path);
				return value;
			}

			if (!variable.Value.Initiated) return ObjectValue.Nullable(keyPath.FullPath);

			//sub variable, e.g. %user.name%, %now+5days%
			var ov = variable.Value.Get<ObjectValue>(keyPath.Path, this) ?? ObjectValue.Nullable(keyPath.FullPath, variable.Value.Initiated);

			return ov;



		}

		public ObjectValue GetObjectValue2(string? originalKey, bool staticVariable = false, object? defaultValueObject = null)
		{
			if (string.IsNullOrEmpty(originalKey)) return new ObjectValue("", null, typeof(Nullable), null, false);
			string key = Clean(originalKey);

			var keyLower = key.ToLower();
			if (IsNow(keyLower))
			{
				return GetNow(key);
			}

			if (ReservedKeywords.IsReserved(key))
			{
				if (keyLower.Equals(ReservedKeywords.MemoryStack, StringComparison.OrdinalIgnoreCase))
				{
					return new ObjectValue(key, this.GetMemoryStack(), typeof(Dictionary<string, ObjectValue>), null);
				}
				else if (keyLower.Equals(ReservedKeywords.GUID, StringComparison.OrdinalIgnoreCase))
				{
					return new ObjectValue(ReservedKeywords.GUID, Guid.NewGuid(), typeof(Guid), null);
				}


				var objV = this.variables.FirstOrDefault(p => p.Key.ToLower() == keyLower);
				if (objV.Key != null && objV.Value != null)
				{
					return objV.Value;
				}


			}

			var objVal = GetObjectValue(key);
			if (objVal.Initiated) return objVal;

			var plan = GetVariableExecutionPlan(originalKey, key, staticVariable);
			if (plan.MathPlan != null)
			{
				plan.ObjectValue = plan.MathPlan.Execute(plan.ObjectValue);
			}

			if (!plan.ObjectValue.Initiated)
			{
				return plan.ObjectValue;
				//return new ObjectValue(key, null, typeof(Nullable), null, false);
			}

			var objectValue = plan.ObjectValue;
			if (plan.JsonPath != null)
			{
				objectValue = ApplyJsonPath(objectValue, plan);
			}

			return ApplyCalls(objectValue, plan.Calls, plan.VariableName);
		}

		private ObjectValue ApplyCalls(ObjectValue objectValue, IEnumerable<string> calls, string variableName)
		{
			foreach (var call in calls)
			{
				if (call.Contains("("))
				{
					objectValue = ExecuteMethod(objectValue, call, variableName);
				}
				else
				{
					objectValue = ExecuteProperty(objectValue, call, variableName);
				}
			}
			return objectValue;
		}

		// %Settings.Name% is the setting Name, asked for when it has none; what follows the name (%Settings.Name.Length%)
		// is read from its value like from any variable.
		private ObjectValue GetSetting(string variableName)
		{
			var key = Clean(variableName);
			var plan = GetVariableExecutionPlan(variableName, key, false);
			var name = plan.Calls[0];
			var value = settings.Get<string>(typeof(Settings), name, "", $"What is settings for {name}:");
			var result = ApplyCalls(new ObjectValue(key, value, typeof(string), null), plan.Calls.Skip(1), plan.VariableName);
			// Named by the whole %Settings.Name.Length%, with no parent, so the text it is in is replaced by it.
			return result.Initiated ? new ObjectValue(key, result.Value, result.Type, null) : result;
		}

		public VariableExecutionPlan GetVariableExecutionPlan(string originalKey, string cleanKey, bool staticVariable)
		{
			if (cleanKey == null) throw new ArgumentNullException(nameof(cleanKey));

			cleanKey = Clean(cleanKey);

			// position%. %item.title
			if (variables.ContainsKey(cleanKey))
			{
				return new VariableExecutionPlan(cleanKey, variables[cleanKey], new List<string>());
			}

			MathPlan? mathPlan = GetMathPlan(originalKey, cleanKey);
			if (mathPlan != null && !cleanKey.Contains(".") && !cleanKey.Contains("["))
			{
				if (variables.ContainsKey(mathPlan.VariableName))
				{
					var ov = variables[mathPlan.VariableName];
					return new VariableExecutionPlan(mathPlan.VariableName, ov, new List<string>(), MathPlan: mathPlan);
				}
			}

			string[] keySplit = cleanKey.Split('.');
			int index = -1;
			string dictKey = "";
			string? jsonPath = null;
			string variableName = keySplit[0].TrimStart('%').TrimEnd('%');
			if (keySplit.Length > 1 && Regex.IsMatch(keySplit[1], "^[0-9]+$"))
			{
				variableName += $"[{keySplit[1]}]";
				keySplit = keySplit.Where((source, index) => index != 1).ToArray();

			}
			ObjectValue? objectValue = null;
			if (variableName.Contains("[") && variableName.Contains("]"))
			{
				var numberData = variableName.Remove(0, variableName.IndexOf("[") + 1);
				if (numberData.IndexOf("]") != -1)
				{
					variableName = variableName.Substring(0, variableName.IndexOf("["));
					objectValue = GetObjectValue(variableName);

					numberData = numberData.Substring(0, numberData.IndexOf("]")).Trim();
					if (objectValue.Initiated && objectValue.Value.GetType().Name.StartsWith("Dictionary"))
					{
						if (numberData.StartsWith("%") && numberData.EndsWith("%"))
						{
							dictKey = Get(numberData)?.ToString() ?? "";
						}
						else
						{
							dictKey = numberData.Replace("\"", "");
						}
					}
					else
					{
						if (!int.TryParse(numberData, out index))
						{
							if (variables.TryGetValue(numberData, out var indexObjectValue))
							{
								index = (indexObjectValue.Value as int? ?? -1);
							}
						}
					}
				}
			}
			else if (originalKey.Contains("[") && originalKey.Contains("]"))
			{
				(dictKey, index, string? arrayKey) = GetArrayValue(originalKey, variableName);
				if (index != -1 && !long.TryParse(arrayKey, out _))
				{

					for (int i = 0; i < keySplit.Length; i++)
					{
						keySplit[i] = keySplit[i].Replace("[" + arrayKey + "]", "[" + index + "]");
					}

				}
				else if (dictKey != "")
				{
					throw new NotImplementedException();
				}
			}

			List<string> calls;
			if (objectValue == null) objectValue = GetObjectValue(variableName);

			if (objectValue.Value == null)
			{
				calls = GetCalls(keySplit, jsonPath);
				return new VariableExecutionPlan(variableName, objectValue, calls, index, jsonPath, mathPlan);
			}
			object? targetObject = objectValue.Value;
			var valueType = objectValue.Value.GetType();
			if (index != -1 || dictKey != "")
			{
				targetObject = GetItemFromListOrDictionary(objectValue, index, dictKey, variableName).Value;
			}

			if (targetObject is JToken jToken && keySplit.Length > 0)
			{
				string path = string.Join(".", keySplit.Skip(1));
				if (index != -1)
				{
					jsonPath = $"$[{index}]." + path;
				}
				else if (!path.Contains("(") && !path.Contains(")"))
				{
					string tempJsonPath = "$." + path;
					if (jToken.SelectTokens(tempJsonPath).ToArray().Length > 0)
					{
						jsonPath = tempJsonPath;
					}
				}
			}

			if (jsonPath == null && ((index == -1 && dictKey == "" && cleanKey.Contains("[") && cleanKey.Contains("]")) || (targetObject is JObject || targetObject is JArray)))
			{
				jsonPath = null;
				if (keySplit.Length == 1 && keySplit[0].Contains("[") && keySplit[0].Contains("]"))
				{
					jsonPath = ExtractArrayJsonPath(keySplit, jsonPath, 0);
				}
				for (int i = 1; i < keySplit.Length; i++)
				{
					if (!keySplit[i].Contains("(") && !HasProperty(targetObject, keySplit[i]))
					{
						if (jsonPath == null)
						{
							jsonPath = "$" + ((valueType == typeof(JObject)) ? "" : "..");
						}

						if (jsonPath != null && !jsonPath.EndsWith(".")) jsonPath += ".";
						if (keySplit[i].Contains("[") && keySplit[i].Contains("]"))
						{
							jsonPath = ExtractArrayJsonPath(keySplit, jsonPath, i);
						}
						else
						{

							jsonPath += keySplit[i];
						}

					}
				}
			}
			calls = GetCalls(keySplit, jsonPath);

			return new VariableExecutionPlan(variableName, objectValue, calls, index, jsonPath, mathPlan, targetObject ?? objectValue.Value);
		}

		private (string, int, string?) GetArrayValue(string originalKey, string variableName)
		{
			string key = originalKey.Trim('%');
			string dictKey = "";
			int index = -1;
			var match = Regex.Match(key, @"\[(?<indexName>.*)\]");
			if (match == null) return ("", -1, null);

			var indexName = match.Groups["indexName"].Value;
			var objectValue = GetObjectValue(indexName);
			if (objectValue.Initiated && objectValue.Value != null && objectValue.Value.GetType().Name.StartsWith("Dictionary"))
			{

				if (indexName.StartsWith("%") && indexName.EndsWith("%"))
				{
					dictKey = Get(indexName)?.ToString() ?? "";
				}
				else
				{
					dictKey = indexName.Replace("\"", "");
				}
			}
			else
			{
				if (!int.TryParse(indexName, out index))
				{
					if (variables.TryGetValue(indexName, out var indexObjectValue))
					{
						int.TryParse(indexObjectValue.Value.ToString(), out index);
					}
				}
			}

			return (dictKey, index, indexName);
		}

		public MathPlan? GetMathPlan(string originalKey, string cleanKey)
		{
			string key = originalKey.Trim('%');

			var operators = new[] { '+', '-', '*', '/', '^' };

			int index = key.IndexOfAny(operators);
			if (index == -1)
				return null;

			string cleanVariable = key.Substring(0, index);
			string variable = key.Substring(index);
			int operatorCounter = 0;
			char? @operator = null;
			object? operand = null;
			for (int i = 0; i < variable.Length; i++)
			{
				bool isOperator = operators.Any(p => p == variable[i]);
				if (isOperator)
				{
					operatorCounter++;
					@operator = variable[i];
				}
				else
				{
					var tmp = variable.Substring(i);
					if (long.TryParse(tmp, out long result))
					{
						operand = result;
					}
					else if (decimal.TryParse(tmp, NumberFormatInfo.InvariantInfo, out decimal result2))
					{
						operand = result2;
					}
					i = variable.Length;
				}
			}
			if (operand == null && operatorCounter > 0) operand = operatorCounter;
			if (@operator == null || operand == null) return null;

			return new MathPlan(cleanVariable, (char)@operator, operand);
		}

		public bool HasProperty(object? obj, string? propertyName)
		{
			if (obj == null) return false;
			if (propertyName == null) return false;

			return obj.GetType().GetProperties().FirstOrDefault(p => p.Name.ToLower() == propertyName.ToLower()) != null;
		}
		public bool HasMethod(object? obj, string methodName)
		{
			if (obj == null) return false;
			if (methodName == null) return false;

			return obj.GetType().GetMethods().FirstOrDefault(p => p.Name.ToLower() == methodName.ToLower()) != null;
		}

		private static string? ExtractArrayJsonPath(string[] keySplit, string? jsonPath, int i)
		{
			var match = Regex.Match(keySplit[i], @"\[(?<number>[0-9]+)\]");
			if (match != null)
			{
				if (int.TryParse(match.Groups["number"].Value, out var number))
				{
					if (i == 0)
					{
						return $"$[{number}]";
					}

					if (i > 0)
					{
						return jsonPath + keySplit[i].Replace(match.Value, $"[{number}]");
					}
				}
			}

			return jsonPath;
		}

		private List<string> GetCalls(string[] keySplit, string? jsonPath)
		{
			var calls = new List<string>();
			for (int i = 1; i < keySplit.Length; i++)
			{
				var section = keySplit[i];
				if (jsonPath != null && jsonPath.Contains("." + section)) continue;
				if (!section.Contains("(")) //property
				{
					calls.Add(section);
				}
				else if (section.Contains("("))
				{
					calls.Add(section);
				}
			}
			return calls;
		}

		private ObjectValue GetItemFromListOrDictionary(ObjectValue objectValue, int index, string dictKey, string variableName)
		{
			if (objectValue.Value == null) return objectValue;

			if (objectValue.Value is IList list)
			{
				if (list.Count >= index)
				{
					var item = list[index];

					objectValue = new ObjectValue(variableName, item, item.GetType(), objectValue);
				}
				else
				{
					throw new IndexOutOfRangeException($"Item count in {variableName} is {list.Count} but you are trying to get nr {index} which is higher then the count");
				}
			}
			else if (objectValue.Value is IEnumerable enumerator)
			{
				if (dictKey != "")
				{
					var dict = objectValue.Value as IDictionary;
					if (dict.Contains(dictKey))
					{
						objectValue = new ObjectValue(variableName, dict[dictKey], dict[dictKey].GetType(), objectValue);
					}
					else
					{
						return ObjectValue.Null;
						throw new KeyNotFoundException($"Could not find {dictKey} in {variableName}");
					}
				}
				else
				{
					int counter = 1;
					foreach (var item in enumerator)
					{
						if (counter++ == index)
						{
							objectValue = new ObjectValue(variableName, item, item.GetType(), objectValue);
							break;
						}
					}
				}
			}
			return objectValue;
		}




		private ObjectValue ApplyJsonPath(ObjectValue objectValue, VariableExecutionPlan plan)
		{
			if (objectValue.Value == null) return objectValue;

			var objType = objectValue.Value.GetType();
			if (objType != typeof(JObject) && objType != typeof(JArray))
			{
				var json = JsonConvert.SerializeObject(objectValue.Value);
				var jsonObject = JsonConvert.DeserializeObject(json);

				var newObjectValue = new ObjectValue(objectValue.Name, jsonObject, jsonObject.GetType(), objectValue.Parent, objectValue.Initiated);
				newObjectValue.Events = objectValue.Events;
				objectValue = newObjectValue;
				objType = objectValue.Value.GetType();
			}
			IEnumerable<JToken>? tokens = null;
			if (objType == typeof(JObject) && plan.JsonPath != null)
			{
				tokens = ((JObject)objectValue.Value).SelectTokens(plan.JsonPath);

			}
			else if (objType == typeof(JArray) && plan.JsonPath != null)
			{
				try
				{
					tokens = ((JArray)objectValue.Value).SelectTokens(plan.JsonPath);
				}
				catch
				{
					if (plan.JsonPath == "$..")
					{
						tokens = ((JArray)objectValue.Value).SelectTokens("$");
					}
				}

			}

			if (tokens == null)
			{
				return new ObjectValue(objectValue.Name, null, null, null, false);
			}

			object? val = null;
			if (tokens != null && tokens.Count() > 1)
			{
				val = tokens.ToList();
			}
			else if (tokens != null)
			{
				val = tokens.FirstOrDefault();
			}

			if (val == null)
			{
				return new ObjectValue(objectValue.Name, null, null, null, false);
			}

			string objName = objectValue.Name;
			if (plan.JsonPath != null && plan.JsonPath != "$.." && plan.JsonPath.StartsWith("$."))
			{
				var jsonPath = plan.JsonPath.Substring(1);
				if (jsonPath.StartsWith("..")) jsonPath = jsonPath.Substring(1);
				objName += jsonPath;
			}

			return new ObjectValue(objName, val, val.GetType(), objectValue);

		}


		public void PutForBuilder(string key, object? value)
		{
			AppContext.TryGetSwitch("Runtime", out bool isEnabled);
			if (isEnabled) return;

			if (string.IsNullOrEmpty(key)) return;
			key = Clean(key);
			// While building, a variable an earlier step writes has no value yet, only a type. The type is kept as the
			// type of the value, never as its value: the type name stored as the value was read as data (%idx% was
			// "System.String" and Frames[idx] failed), and the llm was told every such variable is a string.
			var type = value as Type ?? ResolveBuilderType(value as string);
			var objectValue = new ObjectValue(key, null, type, null, false);
			AddOrReplace(this.variables, key, objectValue);
		}

		private static Type? ResolveBuilderType(string? typeName)
		{
			if (string.IsNullOrWhiteSpace(typeName)) return null;
			typeName = typeName.Trim().TrimEnd('?');
			return Type.GetType(typeName) ?? typeof(MemoryStack).Assembly.GetType(typeName) ?? Type.GetType("System." + typeName);
		}

		public void Put(ObjectValue? value, GoalStep? goalStep = null, bool disableEvent = false)
		{
			if (value == null) return;

			AddOrReplace(this.variables, value.Name, value, goalStep, disableEvent);

		}

		public void Put(string originalKey, object? value, bool staticVariable = false,
			bool initialize = true, bool convertToJson = true,
			Properties? properties = null, GoalStep? goalStep = null, bool disableEvent = false, bool own = true)
		{
			if (string.IsNullOrEmpty(originalKey)) return;
			string key = Clean(originalKey);



			if (key.ToLower() == "!memorystack")
			{
				throw new Exception($"{key} is reserved. You must choose another variable name");
			}

			if (IsEnvironmentVariable(key))
			{
				throw new ExceptionWrapper(new Error($"%{key}% is an environment variable and can only be read.", StatusCode: 500));
			}

			// A value written there would never be read: the name answers with the call's own value first.
			var name = GetKeyPath(key)?.VariableName;
			if (name != null && IsPredefined(name))
			{
				throw new ExceptionWrapper(new Error($"%{name}% holds the {name.ToLowerInvariant()} of the call and can only be read, it cannot be set or passed as a parameter. Use another name, e.g. %user%.",
					Key: "ReservedVariable", StatusCode: 500));
			}

			if (value == null && !key.Contains("."))
			{
				AddOrReplace(variables, key, new ObjectValue(key, null, null, null, initialize, properties), goalStep, disableEvent);
				return;
			}

			if (key.StartsWith("Settings.", StringComparison.OrdinalIgnoreCase))
			{
				string settingKey = key.Substring("Settings.".Length).Replace("%", "");
				// An empty value is no value: stored, it was read as the setting ("null" or "").
				if (value == null || (value is string text && text.Length == 0) || (value is JValue { Type: JTokenType.Null }))
				{
					throw new ExceptionWrapper(new Error($"%Settings.{settingKey}% was given no value, so it was not set.",
						Key: PLang.Utils.MissingSettingsHelper.MissingSettingKey, StatusCode: 500));
				}
				settings.Set(typeof(Settings), settingKey, value);
				return;
			}


			if (convertToJson && JsonHelper.IsJson(value))
			{
				string strValue = value.ToString()!.Trim();
				if (strValue.StartsWith("["))
				{
					value = JArray.Parse(strValue);
				}
				else
				{
					value = JObject.Parse(strValue);
				}
			}



			var appVariable = AppVariableName(key);
			if (appVariable != null)
			{
				engine.AppMemoryStack.Put(appVariable, value, staticVariable, initialize, convertToJson, properties, goalStep, disableEvent, own);
				return;
			}

			// The value is stored as it is. A string that looks like a variable, e.g. "%secret%", is text: it can come
			// from a user (a request body, a file), and resolving it here would hand that user any variable or setting.
			var ov = GetObjectValue(originalKey);
			var replaced = ov.Value;
			ov.Value = value;
			if (properties != null) {
				ov.Properties = properties;
			}

			// %order.slot% is a member of %order%, also when there is a variable %slot%.
			var isMember = ov.Parent != null && !(variables.TryGetValue(ov.Name, out var top) && ReferenceEquals(top, ov));
			AddOrReplaceObjectValue(variables, ov, goalStep, disableEvent, own, isMember);
			CloseReplaced(replaced, value);

			return;
		}

		/// <summary>
		/// In the app's memory stack, a value replaced by a new one is closed: no goal ends that could close it.
		/// In a goal's memory stack it is closed when the goal that owns it ends (Documentation/VariableLifetime.md).
		/// </summary>
		private void CloseReplaced(object? replaced, object? value)
		{
			if (!isApp || replaced == null || ReferenceEquals(replaced, value)) return;
			try
			{
				if (replaced is IDisposable disposable) disposable.Dispose();
				else if (replaced is IAsyncDisposable asyncDisposable) asyncDisposable.DisposeAsync().AsTask().GetAwaiter().GetResult();
			}
			catch (Exception)
			{
				// Closing the replaced value must not fail the write of the new one.
			}
		}

		public static void SetJsonValue(JToken jToken, string jsonPath, Object value)
		{
			// Remove the root ($) and split the path
			var tokens = jsonPath.TrimStart('$', '.').Split('.');

			JToken current = jToken;
			for (int i = 0; i < tokens.Length; i++)
			{
				var token = tokens[i];
				if (i == tokens.Length - 1)
				{
					// If it's the last token, set the value
					current[token] = JToken.FromObject(value);
				}
				else
				{
					if (current is JProperty && token == "[0]")
					{
						//we are at the location, do nothing
					}
					else
					{
						// Navigate to or create the next node
						if (current[token] == null)
						{
							current[token] = new JObject();
						}
						current = current[token];
					}
				}
			}
		}

		private void ObjectValueChange(ObjectValue objectValue, ObjectValue? prevObjectValue, GoalStep? goalStep = null, bool disableEvent = false)
		{
			string? eventType = null;
			if (prevObjectValue != null)
			{
				if (prevObjectValue.Initiated)
				{
					eventType = VariableEventType.OnChange;
				}
				else
				{
					eventType = VariableEventType.OnCreate;
				}
			}

			if (!disableEvent && eventType != null)
			{
				CallEvent(eventType, objectValue, goalStep);
			}
		}

		private void AddOrReplaceObjectValue(ConcurrentDictionary<string, ObjectValue> variables, ObjectValue objectValue, GoalStep? goalStep = null, bool disableEvent = false, bool own = true, bool isMember = false)
		{
			// A value that must be disposed belongs to the goal that writes it; a system variable is computed on each read.
			// A value handed to a called goal as a parameter stays with its owner (own: false).
			if (own && objectValue is not DynamicObjectValue && !objectValue.IsSystemVariable)
			{
				if (!isApp) contextAccessor.Current?.CallStack?.Own(objectValue.Value);
				else if (objectValue.Value is IDisposable or IAsyncDisposable) CallStack.OwnByApp(objectValue.Value);
			}

			if (!isMember && variables.TryGetValue(objectValue.Name, out var prevObjectValue))
			{
				objectValue.Events = prevObjectValue.Events;
				variables[objectValue.Name] = objectValue;
				if (!ReferenceEquals(prevObjectValue, objectValue)) CloseReplaced(prevObjectValue.Value, objectValue.Value);
				ObjectValueChange(objectValue, prevObjectValue, goalStep, disableEvent);

				return;
			}

			if (objectValue.Parent == null)
			{
				variables.AddOrUpdate(objectValue.Name, objectValue, (key, oldValue) => objectValue);

				ObjectValueChange(objectValue, null, goalStep, disableEvent);
				return;
			}

			var objectValueToSet = objectValue.Parent;

			var parentObjectValue = objectValueToSet;
			while (parentObjectValue != null)
			{
				if (variables.ContainsKey(parentObjectValue.Name))
				{
					variables[parentObjectValue.Name] = parentObjectValue;
				}
				if (parentObjectValue.Parent != null)
				{
					objectValueToSet = parentObjectValue.Parent;
				}

				parentObjectValue = parentObjectValue.Parent;
			}

			ObjectValue? pvObjectValue = null;
			variables.AddOrUpdate(objectValueToSet.Name, objectValueToSet, (key, oldValue) => {
				pvObjectValue = oldValue;
				return objectValueToSet;
			});
			ObjectValueChange(objectValueToSet, pvObjectValue, goalStep, disableEvent);


		}
		private void AddOrReplace(ConcurrentDictionary<string, ObjectValue> variables, string key, ObjectValue objectValue, GoalStep? goalStep = null, bool disableEvent = false)
		{

			AddOrReplaceObjectValue(variables, objectValue, goalStep, disableEvent);
			return;

			string? eventType = null;
			key = Clean(key).ToLower();
			if (key.Contains("!goal") || key.Contains("!step") || key.Contains("!event"))
			{
				throw new Exception($"The key '{key}' cannot be added to memory stack");
			}

			ObjectValue? prevObjectValue;
			if (key.Contains("."))
			{
				var childObjectValue = GetObjectValue(key);
				if (childObjectValue.Parent != null)
				{
					string childPath = key;
					var ovToSet = objectValue;

					(key, objectValue) = GetTopObjectValueAndKey(childObjectValue);
					prevObjectValue = objectValue;

					objectValue.Set(childObjectValue.PathAsVariable, ovToSet);
				}
				else
				{
					prevObjectValue = childObjectValue;
				}
			}
			else
			{
				prevObjectValue = variables.FirstOrDefault(p => p.Key.Equals(key, StringComparison.OrdinalIgnoreCase)).Value;
			}

			if (prevObjectValue != null)
			{
				if (prevObjectValue.Initiated)
				{
					eventType = VariableEventType.OnChange;
				}
				else
				{
					eventType = VariableEventType.OnCreate;
				}
				objectValue.Events = prevObjectValue.Events;
			}


			variables.AddOrReplace(key, objectValue);
			if (!disableEvent && eventType != null)
			{
				CallEvent(eventType, objectValue, goalStep);
			}

		}

		private (string key, ObjectValue objectValue) GetTopObjectValueAndKey(ObjectValue prevObjectValue)
		{
			var parent = prevObjectValue.Parent ?? prevObjectValue;
			while (parent.Parent != null)
			{
				parent = parent.Parent;
			}
			return (parent.Path, parent);
		}

		private static readonly object _locker = new();

		private void CallEvent(string eventType, ObjectValue objectValue, GoalStep step)
		{
			if (step == null || step.IsEvent) return;

			var context = contextAccessor.Current;
			var events = objectValue.Events.Where(p => p.EventType == eventType);
			foreach (var eve in events)
			{
				if (context.CallStack.IsEventGoalInStack(eve.Id)) continue;

				var goalToCall = new GoalToCallInfo(eve.GoalToCall.Name, eve.GoalToCall.Parameters);
				if (goalToCall.Path == step.Goal.Path) return;

				goalToCall.Parameters.AddOrReplace(ReservedKeywords.VariableName, objectValue.Name);
				goalToCall.Parameters.AddOrReplace(ReservedKeywords.VariableValue, objectValue.Value);
				goalToCall.Parameters.AddOrReplace(ReservedKeywords.IsEvent, true);

				var runtimeEvent = new RuntimeEvent(eve.Id, eventType, "Variable", goalToCall, step);
				context.Event = runtimeEvent;
				
				var task = pseudoRuntime.RunGoal(engine, contextAccessor, step.Goal.RelativeAppStartupFolderPath, goalToCall, step.Goal, runtimeEvent: runtimeEvent);
				var result = task.GetAwaiter().GetResult();

				if (result.Error != null)
				{
					// todo: should call event binding for step 
					throw new ExceptionWrapper(result.Error);
				}
				context.Event = null;
			}
		}

		public bool Contains(string? key)
		{
			if (key == null) return false;
			key = Clean(key);
			if (variables.FirstOrDefault(p => p.Key.Equals(key, StringComparison.OrdinalIgnoreCase)).Key != null)
			{
				return true;
			}
			return false;

		}

		public string Clean(string str)
		{
			return VariableHelper.Clean(str);
		}


		public static object? ConvertToType(object? value, string key, Type targetType)
		{
			if (value == null) return null;
			if (targetType.Name == "Object")
			{
				return value;
			}

			if (targetType.FullName.EndsWith("&"))
			{
				targetType = Type.GetType(targetType.FullName.Substring(0, targetType.FullName.Length - 1));
				if (targetType == null) return null;
			}



			if (targetType.IsGenericType && targetType.GetGenericTypeDefinition() == typeof(Nullable<>))
			{
				// If value is null or empty, return null
				if (value == null || string.IsNullOrEmpty(value.ToString()))
					return null;

				// Get the underlying type of the nullable type
				Type underlyingType = Nullable.GetUnderlyingType(targetType);

				// Convert the value to the underlying type and then convert it to the nullable type
				try
				{
					return TypeHelper.ConvertToType(value, underlyingType);
				}
				catch (Exception ex)
				{
					throw new RuntimeException($"Could not convert %{key}% to {underlyingType.Name} because it is a type of {value.GetType().Name}");
				}
			}
			if (value is IDictionary dictionary)
			{
				return dictionary;

			}
			else if (value is JToken token)
			{
				if (targetType == typeof(string)) return token.ToString();
				return token.ToObject(targetType);
			}
			else if (value is IList list)
			{
				if (value.GetType() == typeof(JArray))
				{
					if (targetType == typeof(string))
					{
						return value.ToString();
					}

					list = (IList)((JArray)value).ToObject(targetType);
					return list;
				}

				if (targetType.FullName.StartsWith("System.Collections.Generic.List`1[[System.String") && value is string[] strArray)
				{
					return strArray.ToList();
				}


				return list;
			}
			else if (value is IEnumerable<KeyValuePair<string, int>> keyValuePairs)
			{
				return keyValuePairs;
			}
			else if (value is IEnumerable<object> objects && value is not JValue)
			{
				//return objects;
			}

			try
			{
				return TypeHelper.ConvertToType(value, targetType);
			}
			catch (Exception ex)
			{
				throw new RuntimeException($"Could not convert %{key}% to {targetType.Name} because it is a type of {value.GetType().Name}");
			}

		}


		private bool IsNow(string keyLower)
		{
			keyLower = keyLower.Replace("%", "");
			return keyLower == "now" || keyLower.StartsWith("now+") || keyLower.StartsWith("now-") || keyLower.StartsWith("now.") ||
				keyLower == "nowutc" || keyLower.StartsWith("nowutc+") || keyLower.StartsWith("nowutc-") || keyLower.StartsWith("nowutc.")
				;
		}

		private ObjectValue GetNow(string key)
		{
			var nowFunc = (key.StartsWith("nowutc")) ? SystemTime.UtcNow : SystemTime.Now;

			if (key.Contains("="))
			{
				string[] strings = key.Split("=");
				key = strings[0].Trim();
				if (DateTime.TryParse(strings[1].Trim(), out DateTime result))
				{
					return new ObjectValue(key, result, typeof(DateTime), null);
				}

			}
			if (key.Contains("+") && !key.Contains("."))
			{
				string[] strings = key.Split("+");
				string addString = strings[1];
				return new ObjectValue(key, CalculateDate(nowFunc, "+", addString), typeof(DateTime), null);
			}
			if (key.Contains("-") && !key.Contains("."))
			{
				string[] strings = key.Split("-");
				string addString = strings[1];
				return new ObjectValue(key, CalculateDate(nowFunc, "-", addString), typeof(DateTime), null);
			}
			if (key.Contains("."))
			{
				var objectValue = new ObjectValue(key, nowFunc(), typeof(DateTime), null);
				if (key.Contains("("))
				{
					objectValue = ExecuteMethod(objectValue, key.Substring(key.IndexOf(".") + 1), "Now");
				}
				else
				{
					objectValue = ExecuteProperty(objectValue, key.Substring(key.IndexOf(".") + 1), "Now");
				}

				if (objectValue.Value != null) return objectValue;

			}

			return new ObjectValue(key, nowFunc(), typeof(DateTime), null);
		}


		private ObjectValue ExecuteProperty(ObjectValue objValue, string propertyDescription, string variableName)
		{
			var obj = objValue.Value;
			if (obj == null) return objValue;

			object? value = null;
			var type = obj.GetType();

			propertyDescription = propertyDescription.Trim();

			AppContext.TryGetSwitch("Builder", out bool isBuilder);
			if (obj is Table table)
			{
				throw new Exception("Dont think this should be used");
				value = table[propertyDescription];
			}
			if (obj is Row row)
			{
				value = row[propertyDescription];
			}
			if (type == typeof(ExpandoObject))
			{
				var expando = ((IDictionary<string, object>)obj);
				var key = expando.Keys.FirstOrDefault(p => p.ToLower() == propertyDescription.ToLower());
				if (key != null)
				{
					value = expando[key];
				}
				else
				{
					value = null;
				}
			}
			else if (obj is NameValueCollection nvc)
			{
				var key = nvc.AllKeys.FirstOrDefault(p => p.ToLower() == propertyDescription.ToLower());
				if (key != null)
				{
					value = nvc[key];
				}
				else
				{
					value = null;
				}
			}
			else
			{
				var property = type.GetProperties().Where(p => p.Name.ToLower() == propertyDescription.ToLower()).FirstOrDefault();
				if (property == null)
				{
					JToken? token = TryConvertToJToken(obj);
					if (token != null)
					{
						IEnumerable<JToken> tokens;
						if (propertyDescription.Contains(" "))
						{
							propertyDescription = "['" + propertyDescription + "']";
						}
						if (token is JArray)
						{
							tokens = ((JArray)token).SelectTokens(propertyDescription);
						}
						else if (token is JObject)
						{
							try
							{
								tokens = ((JObject)token).SelectTokens(propertyDescription);
							}
							catch
							{
								tokens = [];

							}
						}
						else
						{
							tokens = ((JToken)token).SelectTokens(propertyDescription);
						}
						var array = tokens.ToArray();
						if (array.Length != 1)
						{
							value = array;
						}
						else
						{
							value = array[0];
						}

					}
					// Not to throw exception on build if property is not found.
					else if (!isBuilder)
					{
						var strProps = "";
						var propertyNames = obj.GetType().GetProperties().Select(p => p.Name).ToList();

						var properties = propertyNames
							.Select(name => new { Name = name, Distance = name.FuzzyMatchScore(propertyDescription) })
							.OrderBy(x => x.Distance)
							.ThenBy(x => x.Name).ToList();
						string didYouMean = "";
						if (properties.Count > 0)
						{
							if (properties[0].Distance < 5)
							{
								didYouMean = $"Did you mean to use {properties[0].Name}?\n";
							}
							foreach (var cp in properties)
							{
								strProps += $"\t- {cp.Name}{Environment.NewLine}";
							}
						}

						throw new PropertyNotFoundException($"Property '{propertyDescription}' was not found on %{variableName}%. {didYouMean}\nAvailable properties in %{variableName}% are:\n{strProps}\nYou must rewrite your step with a property that exists.");
					}
				}
				else
				{
					value = property.GetValue(obj);
				}
			}

			if (value == null)
			{
				return new ObjectValue(objValue.Name, null, null, null, false);
			}
			var objectValue = new ObjectValue(objValue.Name, value, value.GetType(), objValue);
			return objectValue;

		}

		private JToken? TryConvertToJToken(object obj)
		{
			if (obj is JToken token) return token;
			if (obj is string && JsonHelper.IsJson(obj, out object? parsed)) return (JToken?)parsed;
			if (obj is IList list)
			{
				if (list.Count > 0 && list[0] is JProperty)
				{
					return new JObject(list);
				}
				return JArray.FromObject(obj);
			}
			if (obj is IDictionary dict)
			{
				try
				{
					return JArray.FromObject(obj);
				}
				catch
				{
					return JObject.FromObject(obj);
				}
			}
			if (obj is char or string or float or int or decimal or double) return new JValue(obj.ToString());
			return JObject.FromObject(obj);
		}

		private ObjectValue ExecuteMethod(ObjectValue objValue, string methodDescription, string variableName)
		{
			var obj = objValue.Value;
			if (obj == null) return objValue;

			AppContext.TryGetSwitch("Builder", out bool isBuilder);

			if (methodDescription.ToLower().StartsWith("tojson("))
			{
				string json;
				if (JsonHelper.IsJson(obj))
				{
					json = obj.ToString();
				}
				else
				{
					if (methodDescription.ToLower().StartsWith("tojson(true)"))
					{
						json = JsonConvert.SerializeObject(obj, Formatting.None);
					}
					else
					{
						json = JsonConvert.SerializeObject(obj);
					}
				}

				var objectValue = new ObjectValue(objValue.Name, json, json.GetType(), objValue);
				return objectValue;
			}

			// handle dynamic object Load specially
			if (methodDescription.ToLower() == "load()" && obj is dynamic && obj is IEnumerable enumerable)
			{
				if (enumerable is IDictionary dictionary)
				{
					return new ObjectValue(objValue.Name, dictionary, dictionary.GetType(), objValue);

				}
				else if (enumerable is IList list)
				{
					return new ObjectValue(objValue.Name, list, list.GetType(), objValue);
				}
				else if (enumerable is IEnumerable<KeyValuePair<string, int>> keyValuePairs)
				{
					var dict = keyValuePairs.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
					return new ObjectValue(objValue.Name, dict, dict.GetType(), objValue);
				}
				else if (enumerable is IEnumerable<object> objects)
				{
					var list3 = objects.ToList();
					return new ObjectValue(objValue.Name, list3, list3.GetType(), objValue);
				}

				List<object> list2 = new List<object>();
				foreach (var item in enumerable)
				{
					list2.Add(item);
				}
				return new ObjectValue(objValue.Name, list2, list2.GetType(), objValue); ;
			}

			var methodName = methodDescription.Substring(0, methodDescription.IndexOf("("));
			var paramString = methodDescription.Substring(methodName.Length + 1, methodDescription.Length - methodName.Length - 2).TrimEnd(')');

			var splitParams = paramString.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
			List<object> paramValues = new List<object>();
			splitParams.ForEach(p => paramValues.Add(p));

			var type = obj.GetType();
			var methods = GetMethodsOnType(type, methodName, paramValues, obj).ToList();

			if (methods.Count == 0 && !isBuilder)
			{
				throw new MethodNotFoundException($"Method {methodName} not found on {variableName}");
			}


			for (int b = 0; b < methods.Count; b++)
			{
				var method = methods[b];
				try
				{
					var parameters = method.GetParameters();
					var convertedParams = new object[paramValues.Count];
					for (int i = 0; i < paramValues.Count; i++)
					{
						var paramType = parameters[i].ParameterType;
						if (paramType == typeof(string))
						{
							var paramValue = paramValues[i].ToString().Trim()
									.Replace("\\\\", "\\").Replace("\\\"", "\"");
							if (paramValue.StartsWith("\"") && paramValue.EndsWith("\""))
							{
								paramValue = paramValue.Substring(1, paramValue.Length - 2);
							}
							convertedParams[i] = paramValue;
						}
						else if (paramValues[i].GetType() == paramType)
						{
							convertedParams[i] = paramValues[i];
						}
						else if (paramType.IsGenericType && paramType.GetGenericTypeDefinition() == typeof(IEnumerable<>) && paramValues[i] is IEnumerable)
						{
							convertedParams[i] = paramValues[i];
							method = method.MakeGenericMethod(paramValues[i].GetType().GetGenericArguments()[0]);
						}
						else
						{
							string strValue = paramValues[i].ToString() ?? "";
							if (strValue.StartsWith("\"") && strValue.EndsWith("\""))
							{
								if (paramType.Name == "Char" && strValue.Length == 3)
								{
									strValue = strValue.Replace("\"", "");
								}
								convertedParams[i] = Convert.ChangeType(strValue, paramType);
							}
							else
							{
								var value = Get(paramValues[i].ToString());
								if (value != null)
								{
									convertedParams[i] = Convert.ChangeType(value, paramType);
								}
								else
								{
									convertedParams[i] = Convert.ChangeType(paramValues[i], paramType);
								}
							}
						}
					}

					var result = method.Invoke(obj, convertedParams);
					if (result is Task task)
					{
						task.GetAwaiter().GetResult();

						var taskType = task.GetType();
						if (taskType.IsGenericType && taskType.GetGenericTypeDefinition() == typeof(Task<>))
						{
							var resultProperty = taskType.GetProperty("Result");
							if (resultProperty != null)
							{
								obj = resultProperty.GetValue(obj);
							}
							else
							{
								obj = null;
							}
						}
					}
					else
					{
						obj = result;
					}
					if (obj == null)
					{
						return new ObjectValue(objValue.Name, null, typeof(Nullable), null, false);
					}

					var objectValue = new ObjectValue(objValue.Name, obj, obj.GetType(), null);
					return objectValue;
				}
				catch (Exception ex)
				{
					//if method signature doesnt match, we ignore it. We will write out to log if method cant be found
					continue;
				}
			}


			return objValue;
		}

		private IEnumerable<MethodInfo> GetMethodsOnType(Type type, string methodName, List<object> paramValues, object obj)
		{


			var methods = type.GetMethods().Where(p => p.Name.ToLower() == methodName.ToLower() && p.GetParameters().Length == paramValues.Count);
			if (methods.Count() == 0)
			{
				methods = GetExtensionMethods(type, methodName, obj);
				if (methods != null && methods.Count() > 0)
				{
					paramValues.Insert(0, obj);
				}
			}
			return methods ?? new List<MethodInfo>();

		}

		private IEnumerable<MethodInfo>? GetExtensionMethods(Type extendedType, string methodName, object obj)
		{
			var type = this.GetType().Assembly.GetTypes().FirstOrDefault(p => p.Name == extendedType.Name + "Extension");
			if (type != null)
			{
				var query = from method in type.GetMethods(BindingFlags.Static | BindingFlags.Public)
							where method.IsDefined(typeof(System.Runtime.CompilerServices.ExtensionAttribute), false)
							where method.GetParameters()[0].ParameterType == extendedType
							where method.Name.ToLower() == methodName.ToLower()
							select method;
				return query;
			}

			if (obj is IEnumerable)
			{
				var query2 = from t in Assembly.GetAssembly(typeof(Enumerable)).GetTypes()
							 where t.IsClass && t.Namespace == "System.Linq"
							 select t;

				// Get all the methods within these types
				var methods = query2.SelectMany(t => t.GetMethods()).Distinct();

				// Filter out the methods that match the given name
				return methods.Where(m => m.Name.ToLower() == methodName.ToLower());
			}
			return null;

		}

		// Built once; it used to be compiled on every call.
		private static readonly Regex DateOffsetRegex = new Regex(@"^([0-9]+)\s*([a-zA-Z]+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

		private DateTime CalculateDate(Func<DateTime> nowFunc, string sign, string command)
		{
			var matches = DateOffsetRegex.Matches(command);
			if (matches.Count == 0 || matches[0].Groups.Count != 3) return nowFunc();

			int multiplier = (sign == "+") ? 1 : -1;
			string number = matches[0].Groups[1].Value;
			string function = matches[0].Groups[2].Value;


			if (!int.TryParse(number, out int intValue))
			{
				return nowFunc();
			}

			if (function == "micro")
			{
				return nowFunc().AddMicroseconds(multiplier * intValue);
			}
			if (function == "ms")
			{
				return nowFunc().AddMilliseconds(multiplier * intValue);
			}
			if (function.StartsWith("sec"))
			{
				return nowFunc().AddSeconds(multiplier * intValue);
			}
			if (function.StartsWith("min"))
			{
				return nowFunc().AddMinutes(multiplier * intValue);
			}
			if (function.StartsWith("hour"))
			{
				return nowFunc().AddHours(multiplier * intValue);
			}
			if (function.StartsWith("day"))
			{
				return nowFunc().AddDays(multiplier * intValue);
			}
			if (function.StartsWith("month"))
			{
				return nowFunc().AddMonths(multiplier * intValue);
			}
			if (function.StartsWith("year"))
			{
				return nowFunc().AddYears(multiplier * intValue);
			}


			return nowFunc();
		}


		/// <summary>
		/// Leaves the variable without a value: it reads as not set. Unlike Remove, the events bound to it stay.
		/// </summary>
		public void Unset(string key)
		{
			if (!variables.TryGetValue(VariableHelper.Clean(key).ToLower(), out ObjectValue? objectValue)) return;
			if (objectValue.IsSystemVariable || objectValue is DynamicObjectValue) return;

			objectValue.Value = null;
			objectValue.Initiated = false;
		}

		public void Remove(string key, GoalStep? goalStep = null)
		{
			key = Clean(key).ToLower();
			if (key.Contains("."))
			{
				throw new ArgumentException("When remove item from memory it cannot be a partial of the item. That means you cannot use dot(.)");
			}

			if (variables.Remove(key, out ObjectValue? objectValue) && objectValue != null)
			{
				CallEvent(VariableEventType.OnRemove, objectValue, goalStep);
			}
		}


		private string CleanGoalName(string goalName)
		{
			return Clean(goalName).Replace("!", "");
		}

		private void AddEvent(ObjectValue objectValue, string eventType, string callingGoalHash, GoalToCallInfo goalName, bool waitForResponse = true, int delayWhenNotWaitingInMilliseconds = 100)
		{

			var existingEvent = objectValue.Events.FirstOrDefault(p => p.EventType == eventType && p.GoalToCall.Name == goalName.Name);
			if (existingEvent != null)
			{
				var goalToCall = existingEvent.GoalToCall;
				goalToCall.Parameters = goalName.Parameters;

				existingEvent = existingEvent with
				{
					WaitForResponse = waitForResponse,
					DelayWhenNotWaitingInMilliseconds = delayWhenNotWaitingInMilliseconds,
					GoalToCall = goalToCall
				};

			}
			else
			{
				objectValue.Events.Add(new VariableEvent(eventType, goalName, waitForResponse, delayWhenNotWaitingInMilliseconds, callingGoalHash));
			}
		}

		public void AddOnCreateEvent(string key, GoalToCallInfo goalName, string callingGoalHash, bool staticVariable = false, bool waitForResponse = true,
				int delayWhenNotWaitingInMilliseconds = 0)
		{
			key = Clean(key);

			var objectValue = GetObjectValue(key);
			if (!objectValue.Initiated)
			{
				Put(key, null, staticVariable, false);
				objectValue = GetObjectValue(key);
			}

			AddEvent(objectValue, VariableEventType.OnCreate, callingGoalHash, goalName, waitForResponse, delayWhenNotWaitingInMilliseconds);
			AddOrReplace(variables, key, objectValue);
		}



		public void AddOnChangeEvent(string key, GoalToCallInfo goalName, string callingGoalHash, bool staticVariable = false, bool notifyWhenCreated = true, bool waitForResponse = true, int delayWhenNotWaitingInMilliseconds = 0)
		{
			key = Clean(key);

			var objectValue = GetObjectValue(key, notifyWhenCreated);
			if (!objectValue.Initiated)
			{
				Put(key, null, staticVariable, notifyWhenCreated);
				objectValue = GetObjectValue(key, notifyWhenCreated);
			}
			;

			AddEvent(objectValue, VariableEventType.OnChange, callingGoalHash, goalName, waitForResponse, delayWhenNotWaitingInMilliseconds);
			AddOrReplace(variables, key, objectValue);

		}


		public void AddOnRemoveEvent(string key, GoalToCallInfo goalName, string callingGoalHash, bool staticVariable = false, bool waitForResponse = true, int delayWhenNotWaitingInMilliseconds = 0)
		{
			key = Clean(key);

			var objectValue = GetObjectValue(key, staticVariable);
			if (objectValue == null) return;


			AddEvent(objectValue, VariableEventType.OnRemove, callingGoalHash, goalName, waitForResponse, delayWhenNotWaitingInMilliseconds);
			AddOrReplace(variables, key, objectValue);


		}

		internal void Clear()
		{
			var newVars = this.variables.Where(p => p.Value.IsSystemVariable).ToList();

			this.variables.Clear();

			foreach (var var in newVars)
			{
				AddOrReplace(variables, var.Key, var.Value);
			}
		}


		public object? LoadVariables(object? obj, bool emptyIfNotFound = true, object? defaultValue = null)
		{
			return variableHelper.LoadVariables(this, obj, emptyIfNotFound, defaultValue);
		}
		public Dictionary<string, object?> LoadVariables(Dictionary<string, object?>? items, bool emptyIfNotFound = true)
		{
			return variableHelper.LoadVariables(this, items, emptyIfNotFound);
		}
	}
}
