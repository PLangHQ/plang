using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NBitcoin.Protocol;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Attributes;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Modules.DbModule;
using PLang.Runtime;
using PLang.Utils;
using System.Collections;
using System.ComponentModel;
using System.Diagnostics;
using System.Dynamic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Web;
using static PLang.Modules.ConditionalModule.ConditionEvaluator;
using static PLang.Modules.DbModule.ModuleSettings;
using static PLang.Modules.DbModule.Program;

namespace PLang.Modules.VariableModule
{
	[Description("Set, Get & Return variable(s). Load and store %variable%s so their value is kept between runs: a step that starts with `load %x%` or `store %x%` (save, persist) names a %variable%, never a table, and belongs here even when it names a datasource, e.g. `store %round%, ds: \"data\"`. Set(NOT if statement) on variable includes condition such as empty or null, and a fallback written as `, default is X`, `, or X if empty` or `?? X`. A step that starts with `set %variable% =` belongs here, never to the database module, even when the word default appears. Saving a %Settings.X% belongs here too, also for the whole machine: `set machine setting %Settings.ApiKey% = %key%` is never the environment module.A step that sets something that is not written as a %variable% is not a variable step: `set debug mode = false`, `set debug mode on` and `remove debug mode` switch the app's debug mode and belong to the environment module, `set culture to is-IS` too. Bind onCreate, onChange, onRemove events to variable. Trim variable for llm. Use this module on `- return %variable`. Modify datetime (%now%, etc.)")]
	[Effect(Effects.None)]
	public class Program : BaseProgram
	{
		private readonly ISettings settings;
		private readonly ProgramFactory programFactory;
		private new readonly VariableHelper variableHelper;

		public Program(ISettings settings, ProgramFactory programFactory, VariableHelper variableHelper) : base()
		{
			this.settings = settings;
			this.programFactory = programFactory;
			this.variableHelper = variableHelper;
		}

		private const string DataSourceNameDescription = "The datasource the step names, e.g. data in `ds: \"data\"`. Leave it out when the step names none: the app's default datasource is used";

		private async Task<(DataSource?, IError?)> GetDataSource(string? dataSourceName)
		{
			var db = programFactory.GetProgram<DbModule.Program>(goalStep);
			return await db.GetDataSourceOrDefault(dataSourceName);
		}
		[Description("Loads %variable%s that an earlier run saved with store. A variable that has not been stored is empty")]
		[Example("load %step%", @"variables=[""%step%""]")]
		[Example("load %step%, ds: \"data\"", @"variables=[""%step%""], dataSourceName=""data""")]
		public async Task<(object?, IError?)> Load([HandlesVariable] List<string> variables, [Description(DataSourceNameDescription)] string? dataSourceName = null)
		{
			Dictionary<string, object?> varsWithValue = new();
			foreach (var variable in variables)
			{
				varsWithValue.Add(variable, null);
			}

			var (dataSource, error) = await GetDataSource(dataSourceName);
			if (error != null) return (null, error);

			return await LoadWithDefaultValueInternal(varsWithValue, dataSource);
		}

		[Description(@"Loads(not setting a variable) %variable%s that an earlier run saved with store, each with a default value used when it has not been stored. key: variable name, value: default value. example: load %age%, default 10 => key:%age% value:10")]
		[Example("load %step%, set as 1 if empty", @"variablesWithDefaultValue={""%step%"": 1}")]
		[Example("load %samples%, default []", @"variablesWithDefaultValue={""%samples%"": []}")]
		[Example("load %round%, default 0, ds: \"data\"", @"variablesWithDefaultValue={""%round%"": 0}, dataSourceName=""data""")]
		public async Task<(object?, IError?)> LoadWithDefaultValue([HandlesVariable] Dictionary<string, object?> variablesWithDefaultValue, [Description(DataSourceNameDescription)] string? dataSourceName = null)
		{
			var (dataSource, error) = await GetDataSource(dataSourceName);
			if (error != null) return (null, error);

			return await LoadWithDefaultValueInternal(variablesWithDefaultValue, dataSource);
		}

		private async Task<(object?, IError?)> LoadWithDefaultValueInternal([HandlesVariable] Dictionary<string, object?> variablesWithDefaultValue, DataSource dataSource)
		{
			var db = programFactory.GetProgram<DbModule.Program>(goalStep);

			// With no ReturnValues on the step, each loaded variable is put into the memory stack under
			// its own name (a path such as %user.settings% is resolved by the string overload of Put).
			// With ReturnValues, the values are returned and go into the variables the step writes to.
			bool putIntoMemoryStack = function?.ReturnValues == null || function.ReturnValues.Count == 0;
			List<ObjectValue> objects = new();
			foreach (var variable in variablesWithDefaultValue)
			{
				List<ParameterInfo> parameters = new();
				parameters.Add(new ParameterInfo("System.String", "variable", variable.Key));
				try
				{
					var result = await db.Select(dataSource, "SELECT * FROM __Variables__ WHERE variable=@variable", parameters);
					if (result.Error != null && result.Error.Message.Contains("no such table"))
					{
						var createTableResult = await CreateVariablesTable(db, dataSource);
						if (createTableResult.Error != null) return (null, createTableResult.Error);
						return await LoadWithDefaultValueInternal(variablesWithDefaultValue, dataSource);
					}
					if (result.Error != null) return (null, result.Error);

					object? defaultValue = variable.Value;
					if (VariableHelper.IsVariable(variable.Value))
					{
						defaultValue = memoryStack.Get(variable.Value!.ToString());
					}

					var json = (result.Table != null && result.Table.Count > 0) ? (result.Table[0] as Row)?["value"]?.ToString() : null;
					var value = (json == null) ? defaultValue : JsonConvert.DeserializeObject(json);

					if (putIntoMemoryStack)
					{
						memoryStack.Put(variable.Key, value, goalStep: goalStep);
					}
					else
					{
						objects.Add(new ObjectValue(variable.Key, value));
					}
				}
				catch (Exception ex)
				{
					if (ex.Message.Contains("no such table"))
					{
						return (null, null);
					}
					throw;
				}

			}
			if (objects.Count == 1)
			{
				return (objects[0], null);
			}
			if (objects.Count == 0) return (null, null);

			return (objects, null);
		}

		// __Variables__ holds this runtime's local state, not data to replay or sync, so its writes
		// are never recorded in __Events__, even on a datasource that keeps history.
		private async Task<(long, IError? Error)> CreateVariablesTable(DbModule.Program db, DataSource dataSource)
		{
			return await db.WriteWithoutEventSourcing(dataSource, @"CREATE TABLE __Variables__ (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    variable TEXT NOT NULL UNIQUE,
    value TEXT,
    created DATETIME DEFAULT CURRENT_TIMESTAMP,
    updated DATETIME DEFAULT CURRENT_TIMESTAMP,
    expires DATETIME
);");

		}

		[Description("Set value to a variable then Store/Save variable(s) in a persistant storage. The storing of the variables must be defined by user.")]
		public async Task<IError?> SetValueAndStore([HandlesVariable] Dictionary<string, object> variables, [Description(DataSourceNameDescription)] string? dataSourceName = null)
		{
			var (dataSource, error) = await GetDataSource(dataSourceName);
			if (error != null) return error;

			List<string> vars = new();
			foreach (var variable in variables)
			{
				object value = variable.Value;
				if (VariableHelper.IsVariable(variable.Value))
				{
					value = memoryStack.Get(variable.Value.ToString());
				}
				else if (VariableHelper.ContainsVariable(variable.Value))
				{
					value = memoryStack.LoadVariables(variable.Value);
				}

				memoryStack.Put(variable.Key, value);
				vars.Add(variable.Key);
			}
			return await Store(vars, dataSource!);
		}
		[Description("Store/Save %variable%s in a persistant storage, so a later run can load them. `store %x%` names a variable, never a table")]
		[Example("store %round%", @"variables=[""%round%""]")]
		[Example("store %samples%, %round%, ds: \"data\"", @"variables=[""%samples%"", ""%round%""], dataSourceName=""data""")]
		public async Task<IError?> Store([HandlesVariable] List<string> variables, [Description(DataSourceNameDescription)] string? dataSourceName = null)
		{
			var (dataSource, error) = await GetDataSource(dataSourceName);
			if (error != null) return error;

			return await Store(variables, dataSource!);
		}


		internal async Task<IError?> Store([HandlesVariable] List<string> variables, DataSource dataSource)
		{
			if (dataSource!.TypeFullName != typeof(SqliteConnection).FullName)
			{
				return new ProgramError("Only sqlite is supported");
			}

			var db = programFactory.GetProgram<DbModule.Program>(goalStep);
			foreach (var variable in variables)
			{
				var value = memoryStack.Get(variable);
				if (value == null) continue;

				List<ParameterInfo> parameters = new();
				parameters.Add(new ParameterInfo("System.String", "variable", variable));
				parameters.Add(new ParameterInfo("System.String", "value", JsonConvert.SerializeObject(value)));

				var (rowsAffected, error) = await db.WriteWithoutEventSourcing(dataSource, "INSERT INTO __Variables__ (variable, value) VALUES (@variable, @value) ON CONFLICT(variable) DO UPDATE SET value = excluded.value;", parameters);

				if (error != null)
				{
					if (error.Message.Contains("no such table"))
					{
						var createTableResult = await CreateVariablesTable(db, dataSource);
						if (createTableResult.Error != null) return createTableResult.Error;

						return await Store(variables, dataSource);
					}
					return error;
				}

				if (rowsAffected == 0) return new ProgramError($"Variable was not updated. It should always be updated. Something is wrong. {ErrorReporting.CreateIssueShouldNotHappen}", goalStep);
			}
			return null;
		}

		// `return %result%` was coming back with no variables at all, roughly once in four builds,
		// which ends the goal and returns nothing. The rule was buried at the end of one long line.
		[Description("Return one or more variables out of the goal. variables is always set: a step that names a variable to return always has at least one entry.")]
		[Example("return %result%", @"variables={""result"": ""%result%""}")]
		[Example("return %total%, %count%", @"variables={""total"": ""%total%"", ""count"": ""%count%""}")]
		[Example("return %user.name% as %name%", @"variables={""name"": ""%user.name%""}")]
		[Example("return !callback=%callback%", @"variables={""!callback"": ""%callback%""}")]
		public async Task<IError?> Return(
			[Description("The name of each entry is what the value is returned as, without the percent signs. A step that just names a variable returns it under its own name, e.g. `return %name%` gives {\"name\": \"%name%\"}. A name starting with ! is a property, e.g. !callback")]
			[HandlesVariable] Dictionary<string, object> variables)
		{
			if (variables == null) return new EndGoal(false, goal, goalStep, "", Levels: 0);

			var returnValues = new List<ObjectValue>();
			var properties = new Properties();

			// A name starting with ! is a property, except %!app.name%, which is a variable of the app.
			static bool IsProperty(string key) => key.StartsWith("!") && MemoryStack.AppVariableName(key) == null;

			var propertyVars = variables.Where(p => IsProperty(p.Key));
			foreach (var property in propertyVars)
			{
				var value = memoryStack.LoadVariables(property.Value);
				if (value != null)
				{
					var ov = new ObjectValue(property.Key, value, value.GetType());
					properties.Add(ov);
				}
			}

			var vars = variables.Where(p => !IsProperty(p.Key));
			foreach (var variable in vars)
			{
				if (variable.Value is string str && VariableHelper.IsVariable(str))
				{
					var objectValue = memoryStack.GetObjectValue(str);
					if (objectValue != null && !objectValue.Initiated) return new ProgramError($"Variable '{str}' does not exist. Is there a typo?");

					if (objectValue == null) objectValue = ObjectValue.Nullable(variable.Key);
					objectValue.Properties.AddRange(properties);

					returnValues.Add(objectValue);

				}
				else
				{
					var value = memoryStack.LoadVariables(variable.Value);
					if (value != null)
					{
						returnValues.Add(new ObjectValue(variable.Key, value, properties: properties));
					}
				}
			}


			return new Return(returnValues);
		}


		public async Task OnCreateVariablesListener([HandlesVariable] List<string> keys, [HandlesVariable] GoalToCallInfo goalName, bool waitForResponse = true, int delayWhenNotWaitingInMilliseconds = 50)
		{
			foreach (var key in keys)
			{
				memoryStack.AddOnCreateEvent(key, goalName, goal.Hash, false, waitForResponse, delayWhenNotWaitingInMilliseconds);
			}
		}

		public async Task OnChangeVariablesListener([HandlesVariable] List<string> keys, [HandlesVariable] GoalToCallInfo goalName, bool notifyWhenCreated = true, bool waitForResponse = true, int delayWhenNotWaitingInMilliseconds = 50)
		{
			foreach (var key in keys)
			{
				memoryStack.AddOnChangeEvent(key, goalName, goal.Hash, false, notifyWhenCreated, waitForResponse, delayWhenNotWaitingInMilliseconds);
				if (notifyWhenCreated)
				{
					memoryStack.AddOnCreateEvent(key, goalName, goal.Hash, false, waitForResponse, delayWhenNotWaitingInMilliseconds);

				}
			}
		}


		public async Task OnRemoveVariablesListener([HandlesVariable] List<string> keys, [HandlesVariable] GoalToCallInfo goalName, bool waitForResponse = true, int delayWhenNotWaitingInMilliseconds = 50)
		{
			foreach (var key in keys)
			{
				memoryStack.AddOnRemoveEvent(key, goalName, goal.Hash, false, waitForResponse, delayWhenNotWaitingInMilliseconds);
			}
		}

		public async Task<string?> GetEnvironmentVariable(string key)
		{
			return Environment.GetEnvironmentVariable(key);
		}
		[Description("Reads one value out of json (an object, a list or a json text) at a path that is itself data, e.g. `get value at path %path% from %json%, write to %v%` with %path% = \"choices[0].message.content\". The path is names separated by dots and [index] for a list. A path that is not there gives an empty value, or an error when failIfMissing is true")]
		[PLang.Attributes.Example("get value at path %path% from %json%, write to %value%", "path=\"%path%\", source=\"%json%\", ReturnValue=%value%")]
		[PLang.Attributes.Example("get value at path \"a.b[2].c\" from %json%, fail if missing, write to %value%", "path=\"a.b[2].c\", source=\"%json%\", failIfMissing=true, ReturnValue=%value%")]
		public async Task<(object?, IError?)> GetValueAtPath(string path, [HandlesVariable] object? source, bool failIfMissing = false)
		{
			if (string.IsNullOrWhiteSpace(path)) return (null, new ProgramError("The path is empty", goalStep, function, Key: "InvalidPath"));

			var value = source is string key && VariableHelper.IsVariable(key) ? memoryStack.LoadVariables(key) : source;
			JToken? json;
			try
			{
				json = value switch
				{
					null => null,
					JToken token => token,
					string text when text.TrimStart().StartsWith('{') || text.TrimStart().StartsWith('[') => JToken.Parse(text),
					_ => JToken.FromObject(value)
				};
			}
			catch (Newtonsoft.Json.JsonException ex)
			{
				return (null, new ProgramError($"The source is not json: {ex.Message}", goalStep, function, Key: "InvalidJson"));
			}

			JToken? found;
			try
			{
				found = json?.SelectToken(path.Trim());
			}
			catch (Newtonsoft.Json.JsonException ex)
			{
				return (null, new ProgramError($"The path '{path}' is not valid: {ex.Message}", goalStep, function, Key: "InvalidPath"));
			}

			if (found == null || found.Type == JTokenType.Null)
			{
				return failIfMissing ? (null, new ProgramError($"There is nothing at the path '{path}'", goalStep, function, Key: "PathNotFound", StatusCode: 404)) : (null, null);
			}
			return (found is JValue leaf ? leaf.Value : found, null);
		}

		public async Task<object?> LoadVariables([HandlesVariable] string key)
		{
			var content = memoryStack.Get(key);
			if (content == null) return null;

			return memoryStack.LoadVariables(content);
		}



		[Description(@"Set one variable to a text value written in single/double quotes in the step, e.g. set %name% = ""John"". The wrapping quotes are not part of the value. A quoted text with %variables% written inside it is still a quoted text and belongs here, e.g. set %target% = ""/%path%"" or set %msg% = ""Halló %name%"": the variables are replaced with their values inside the text, and the wrapping quotes are still dropped. Only a value that is not wrapped in quotes at all, a bare %variable%, an object or json, belongs to SetVariable or SetJsonObjectVariable")]
		public async Task SetStringVariable(
			[Description("The variable being set: the name on the LEFT of the =, e.g. target in `set %target% = \"/%path%\"`. Never the value on the right")] [HandlesVariable] string key,
			[Description("What the variable is set to: everything on the RIGHT of the =, with the wrapping quotes dropped, e.g. /%path% in `set %target% = \"/%path%\"`")] [HandlesVariable] string? value = null, [Description("true only when the step says the value is url encoded and should be decoded. false is the normal case")] bool urlDecode = false, [Description("true only when the step says the value is html encoded and should be decoded. false is the normal case")] bool htmlDecode = false, [Description("true only when the step asks for a %variable% written in the value to be kept as literal text instead of being replaced with its value. false is the normal case")] bool doNotLoadVariablesInValue = false, [Description("A fallback, used only when the step itself states one, e.g. `set %x% = %y%, default is 10` or `%y% ?? 10`. When the step just assigns a value, this stays unset: the value belongs to the value parameter, not here")] [HandlesVariable] string? defaultValue = null,
			[Description("true only when the step says `as sensitive`, e.g. `set %token% = \"Bearer %t%\" as sensitive`: the value is never shown in an error, the log or an llm request. false is the normal case")] bool sensitive = false)
		{
			if (value == null) value = defaultValue;

			if (urlDecode) value = HttpUtility.UrlDecode(value);
			if (htmlDecode) value = HttpUtility.HtmlDecode(value);

			object? content = (doNotLoadVariablesInValue) ? value : memoryStack.LoadVariables(value);
			if (sensitive) SensitiveValues.Add(content);
			memoryStack.Put(key, content, goalStep: goalStep);
		}

		[Description(@"Set one variable to a json object or array written out in the step, e.g. set %lookup% = {{""ok"": true, ""code"": ""%code%""}}. The value is the json itself, never a string holding json: {{""ok"":true}} and NOT ""{{\""ok\"":true}}"".")]
		[Example(@"set %result% = {""ok"": true, ""id"": ""%id%""}", @"key=""%result%"", value={""ok"": true, ""id"": ""%id%""}")]
		public async Task SetJsonObjectVariable([HandlesVariable] string key, [HandlesVariable] object? value = null, [Description("true only when the step asks for a %variable% written in the value to be kept as literal text instead of being replaced with its value. false is the normal case")] bool doNotLoadVariablesInValue = false, [Description("A fallback, used only when the step itself states one, e.g. `set %x% = %y%, default is 10` or `%y% ?? 10`. When the step just assigns a value, this stays unset: the value belongs to the value parameter, not here")] [HandlesVariable] object? defaultValue = null)
		{
			if (value == null) value = defaultValue;

			object? content = (doNotLoadVariablesInValue) ? value : memoryStack.LoadVariables(value);
			if (content == null)
			{
				memoryStack.Put(key, content, goalStep: goalStep);
				return;
			}

			// A json array with a %variable% in it is loaded into a list of the real values (VariableHelper.LoadVariablesToJArray);
			// it is the array, not its ToString().
			if (content is JToken || content is System.Collections.IList)
			{
				memoryStack.Put(key, content, goalStep: goalStep);
				return;
			}

			try
			{
				var str = content.ToString().TrimStart();
				if (str.StartsWith("["))
				{
					var jobject = JArray.Parse(content.ToString());
					memoryStack.Put(key, jobject, goalStep: goalStep);
					return;
				}
				else if (str.StartsWith("{"))
				{
					JObject jobject = JObject.Parse(content.ToString());
					memoryStack.Put(key, jobject, goalStep: goalStep);
					return;
				}

				str = JsonConvert.SerializeObject(str);
				var jobj = JsonConvert.DeserializeObject(str);

				memoryStack.Put(key, jobj, goalStep: goalStep);
			}
			catch
			{
				var str = JsonConvert.SerializeObject(content.ToString());
				var jobj = JsonConvert.DeserializeObject(str);

				memoryStack.Put(key, jobj, goalStep: goalStep);
			}

		}
		[Description(@"Set default value of int/long variable. If value already exists it wont be set.")]
		public async Task SetDefaultNumberVariable([HandlesVariable] string key, long? value = null, long? defaultValue = null, long? maxValue = null, long? minValue = null)
		{
			if (minValue != null && value < minValue) value = minValue;
			if (maxValue != null && value > maxValue) value = maxValue;

			var objectValue = memoryStack.GetObjectValue(key, false);
			if (objectValue.Initiated) return;

			memoryStack.Put(key, value ?? defaultValue, goalStep: goalStep);

		}
		[Description(@"Set date time variable. Example: set %lastUpdate% = ""2020-01-01 12:20"", or set %yesterday% = %now.AddDays(-1)%. When date/time being set, format it to ISO 8601.")]
		public async Task<IError?> SetDateTimeVariable([HandlesVariable] string key, object? value = null)
		{
			DateTime? dt = null;
			if (value is DateTime dt2)
			{
				dt = dt2;
			}
			else if (DateTime.TryParse(value.ToString(), out var result))
			{
				dt = result;
			}

			if (dt == null)
			{
				return new ProgramError($"Could not parse '{value?.ToString()}' to date time");
			}

			memoryStack.Put(key, dt, goalStep: goalStep);
			return null;
		}
		[Description(@"Set int/long variable.")]
		public async Task SetNumberVariable([HandlesVariable] string key, long? value = null, long? defaultValue = null, long? maxValue = null, long? minValue = null)
		{
			if (minValue != null && value < minValue) value = minValue;
			if (maxValue != null && value > maxValue) value = maxValue;
			memoryStack.Put(key, value ?? defaultValue, goalStep: goalStep);
		}
		[Description(@"Set double variable.")]
		public async Task SetDoubleVariable([HandlesVariable] string key, double value, double? maxValue = null, double? minValue = null)
		{
			if (minValue != null && value < minValue) value = minValue.Value;
			if (maxValue != null && value > maxValue) value = maxValue.Value;
			memoryStack.Put(key, value, goalStep: goalStep);
		}
		[Description(@"Set multiple double variables.")]
		public async Task SetDoubleVariables([HandlesVariable] Dictionary<string, double> values)
		{
			foreach (var value in values)
			{
				memoryStack.Put(value.Key, value.Value, goalStep: goalStep);
			}
		}
		[Description(@"Set float variable.")]
		public async Task SetFloatVariable([HandlesVariable] string key, float? value = null, float? defaultValue = null)
		{
			memoryStack.Put(key, value ?? defaultValue, goalStep: goalStep);
		}
		[Description(@"Set multiple float variables.")]
		public async Task SetFloatVariable([HandlesVariable] Dictionary<string, float> values)
		{
			foreach (var value in values)
			{
				memoryStack.Put(value.Key, value.Value, goalStep: goalStep);
			}
		}
		[Description(@"Set bool variable width condition.")]
		public async Task<IError?> SetBoolVariableWithCondition([HandlesVariable] string key, SimpleCondition simpleCondition, bool? defaultValue = null)
		{
			var program = engine.GetProgram<ConditionalModule.Program>();
			var result = await program.SimpleCondition(simpleCondition);
			if (result.Item2 != null) return result.Error;
			
			memoryStack.Put(key, result.ReturnValue ?? defaultValue, goalStep: goalStep);
			return null;
		}

		[Description(@"Set bool variable.")]
		public async Task SetBoolVariable([HandlesVariable] string key, bool? value = null, bool? defaultValue = null)
		{
			memoryStack.Put(key, value ?? defaultValue, goalStep: goalStep);
		}

		[Description(@"Set variable by calcuation, e.g. `set %total% = %quantity% * %price%`. Uses NCalc.Expression method, make sure it is valid NCalc expression. Capitalize any functions called like sqrt() into Sqrt()")]
		[Example("set %total% = 5 * %item.amount%, round 4", @"key=""%total%"", expression=""5 * %item.amount%, decimalRound=4")]
		public async Task<IError?> SetVariableWithCalculation([HandlesVariable] string key, string expression, int decimalRound = 2, MidpointRounding? midpointRounding = null)
		{
			var program = GetProgramModule<MathModule.Program>();
			var (result, error) = await program.SolveExpression(expression, decimalRound, midpointRounding);
			if (error != null) return error;

			await SetVariable(key, result);
			return error;
		}

		[Description(@"Set one variable to a value that is not a quoted text: a bare %variable% such as set %question% = %answer.text%, an object, a list or json. Any value the step wraps in quotes belongs to SetStringVariable, including one with %variables% inside it such as set %target% = ""/%path%"": this method keeps the quote characters as part of the value, so %target% would hold the quotes as text and a file read on it finds nothing. A json object or array is the value itself, written as json, and never a string holding json: {{""ok"":true}} and NOT ""{{\""ok\"":true}}"". Written as a string the variable holds text, and reading a property off it, e.g. %lookup.ok%, finds nothing")]
		public async Task SetVariable(
			[Description("The variable being set: the name on the LEFT of the =, e.g. path in `set %path% = %request.query.path%`. Never the variable being read on the right")] [HandlesVariable] string key,
			[Description("What the variable is set to: everything on the RIGHT of the =, e.g. %request.query.path% in `set %path% = %request.query.path%`")] [HandlesVariable] object? value = null, [Description("true only when the step asks for a %variable% written in the value to be kept as literal text instead of being replaced with its value. false is the normal case")] bool doNotLoadVariablesInValue = false, bool keyIsDynamic = false, [Description("Almost always unset. Only when the step says the assignment is conditional on the current value, e.g. `set %x% = 1 only if it is not null`")] object? onlyIfValueIsNot = null, [Description("A fallback, used only when the step itself states one, e.g. `set %x% = %y%, default is 10` or `%y% ?? 10`. When the step just assigns a value, this stays unset: the value belongs to the value parameter, not here")] [HandlesVariable] object? defaultValue = null, [Description("Almost always unset. Only when the step asks for the value to become a particular .NET type, e.g. `set %n% = \"42\" as int`. A value that is simply assigned keeps its own type")] string? FullTypeName = null,
			[Description("true only when the step says `as sensitive`, e.g. `set %pw% = %request.password% as sensitive`: the value is never shown in an error, the log or an llm request. false is the normal case")] bool sensitive = false)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			logger.LogDebug($"         - Start SetVariable (key:{key} | value:{value}) - {stopwatch.ElapsedMilliseconds}");
			key = memoryStack.ComposeName(key);
			if (value == null) value = defaultValue;
			object? content = (doNotLoadVariablesInValue) ? value : memoryStack.LoadVariables(value, true, defaultValue);
			logger.LogDebug($"         - loaded variable - {stopwatch.ElapsedMilliseconds}");
			if (onlyIfValueIsNot?.ToString() == "null" && value == null) return;
			if (onlyIfValueIsNot?.ToString() == "empty" && (value == null || VariableHelper.IsEmpty(value))) return;
			if (onlyIfValueIsNot != null && onlyIfValueIsNot == value) return;

			if (key.Contains("%") && keyIsDynamic)
			{
				var newKey = memoryStack.LoadVariables(key);
				if (!string.IsNullOrWhiteSpace(newKey?.ToString()))
				{
					key = newKey.ToString();
				}
			}

			if (FullTypeName != null && FullTypeName != "System.Object")
			{
				content = TypeHelper.ConvertToType(content, Type.GetType(FullTypeName));
			}

			logger.LogDebug($"         - loaded % - {stopwatch.ElapsedMilliseconds}");
			if (sensitive) SensitiveValues.Add(content);
			memoryStack.Put(key, content, goalStep: goalStep);
			logger.LogDebug($"         - Done put into memorystack - {stopwatch.ElapsedMilliseconds}");
		}

		[Description(@"
Converts 2 dates to a number or timespan, such as days ago.
pattern=days|hours|minutes|seconds|milliseconds|nanoseconds|ticks|totaldays|totalhours|totalminutes|totalseconds|totalmilliseconds|totalnanoseconds")]
		[Example("set %days% = total days between %fromDate% and %toDate%", @"pattern=""totaldays""")]
		public async Task<(object, IError?)> GetTimeSpanRelated(DateTime fromDate, DateTime toDate, string pattern)
		{
			var ts = new TimeSpan(toDate.Ticks - fromDate.Ticks);

			if (pattern.Equals("ticks", StringComparison.OrdinalIgnoreCase)) return (ts.Ticks, null);
			if (pattern.Equals("days", StringComparison.OrdinalIgnoreCase)) return (ts.Days, null);
			if (pattern.Equals("hours", StringComparison.OrdinalIgnoreCase)) return (ts.Hours, null);
			if (pattern.Equals("minutes", StringComparison.OrdinalIgnoreCase)) return (ts.Minutes, null);
			if (pattern.Equals("seconds", StringComparison.OrdinalIgnoreCase)) return (ts.Seconds, null);
			if (pattern.Equals("milliseconds", StringComparison.OrdinalIgnoreCase)) return (ts.Milliseconds, null);
			if (pattern.Equals("nanoseconds", StringComparison.OrdinalIgnoreCase)) return (ts.Nanoseconds, null);
			if (pattern.Equals("totaldays", StringComparison.OrdinalIgnoreCase)) return (ts.TotalDays, null);
			if (pattern.Equals("totalhours", StringComparison.OrdinalIgnoreCase)) return (ts.TotalHours, null);
			if (pattern.Equals("totalminutes", StringComparison.OrdinalIgnoreCase)) return (ts.TotalMinutes, null);
			if (pattern.Equals("totalseconds", StringComparison.OrdinalIgnoreCase)) return (ts.TotalSeconds, null);
			if (pattern.Equals("totalmilliseconds", StringComparison.OrdinalIgnoreCase)) return (ts.TotalMilliseconds, null);
			if (pattern.Equals("totalnanoseconds", StringComparison.OrdinalIgnoreCase)) return (ts.TotalNanoseconds, null);

			return (ts, null);
		}

		[Description(@"Set two or more variables in one step where at least one of them has a default value, e.g. set %page% = %request.query.page% ?? 1, %size% = 20. When no variable has a default, SetValuesOnVariables is the method. Number can be represented with _, e.g. 100_000. A json object or array is the value itself, written as json, and never a string holding json: {{""ok"":true}} and NOT ""{{\""ok\"":true}}"". Written as a string the variable holds text, and reading a property off it, e.g. %lookup.ok%, finds nothing. onlyIfValueIsSet can be define by user, null|""null""|""empty"" or value a user defines. Be carefull, there is difference between null and ""null"", to be ""null"" is must be defined by user.")]
		public async Task SetVariables([HandlesVariableAttribute] Dictionary<string, Tuple<object?, object?>?> keyValues, [Description("true only when the step asks for a %variable% written in the value to be kept as literal text instead of being replaced with its value. false is the normal case")] bool doNotLoadVariablesInValue = false, bool keyIsDynamic = false, [Description("Almost always unset. Only when the step says the assignment is conditional on the current value, e.g. `set %x% = 1 only if it is not null`")] object? onlyIfValueIsNot = null)
		{
			foreach (var key in keyValues)
			{
				await SetVariable(key.Key, key.Value?.Item1 ?? key.Value?.Item2, doNotLoadVariablesInValue, keyIsDynamic, onlyIfValueIsNot);
			}
		}
		[Description(@"Set two or more variables in one step, none of them with a default value, e.g. set %page% = %request.body.page%, %note% = %request.body.note%. If any variable has a default, SetVariables is the method. A json object or array is the value itself, written as json, and never a string holding json: {{""ok"":true}} and NOT ""{{\""ok\"":true}}"". Written as a string the variable holds text, and reading a property off it, e.g. %lookup.ok%, finds nothing.  onlyIfValueIsSet can be define by user, null|""null""|""empty"" or value a user defines. Be carefull, there is difference between null and ""null"", to be ""null"" is must be defined by user.")]
		public async Task SetValuesOnVariables([HandlesVariableAttribute] Dictionary<string, object?> keyValues, [Description("true only when the step asks for a %variable% written in the value to be kept as literal text instead of being replaced with its value. false is the normal case")] bool doNotLoadVariablesInValue = false, bool keyIsDynamic = false, [Description("Almost always unset. Only when the step says the assignment is conditional on the current value, e.g. `set %x% = 1 only if it is not null`")] object? onlyIfValueIsNot = null)
		{
			foreach (var key in keyValues)
			{
				await SetVariable(key.Key, key.Value, doNotLoadVariablesInValue, keyIsDynamic, onlyIfValueIsNot);
			}

		}



		[Description(@"Set default value on variables if not set, good for setting value if variable is empty. Number can be represented with _, e.g. 100_000. A json object or array is the value itself, written as json, and never a string holding json: {{""ok"":true}} and NOT ""{{\""ok\"":true}}"". Written as a string the variable holds text, and reading a property off it, e.g. %lookup.ok%, finds nothing.  onlyIfValueIsSet can be define by user, null|""null""|""empty"" or value a user defines. Be carefull, there is difference between null and ""null"", to be ""null"" is must be defined by user.
Example:
`set default value %name% = %request.body.name%, %zip% = %request.body.zip%` => [{key=%name%, value=%request.body.zip%}, {key=%zip%, value=%request.body.zip%}]
`set default value %target% = ""#body"" => {key=%target%, value=""#body""}

Bad (dont use for):
`set default %page% = %request.query.page% ?? 1` => use:SetValueOnVariablesOrDefaultIfValueIsEmpty
")]
		public async Task SetDefaultValueOnVariables([HandlesVariableAttribute] Dictionary<string, object?> keyValues, [Description("true only when the step asks for a %variable% written in the value to be kept as literal text instead of being replaced with its value. false is the normal case")] bool doNotLoadVariablesInValue = false, bool keyIsDynamic = false, [Description("Almost always unset. Only when the step says the assignment is conditional on the current value, e.g. `set %x% = 1 only if it is not null`")] object? onlyIfValueIsNot = null)
		{
			foreach (var key in keyValues)
			{
				var objectValue = memoryStack.GetObjectValue(memoryStack.ComposeName(key.Key), false);
				if (objectValue.Initiated && objectValue.Value != null) continue;

				await SetVariable(key.Key, key.Value, doNotLoadVariablesInValue, keyIsDynamic, onlyIfValueIsNot);
			}

		}

		public async Task<IError?> SetVariableWithCondition([HandlesVariableAttribute] string variableName, object value, object valueIfTrue, object valueIfFalse)
		{
			if (value is string str)
			{
				return await SetVariableWithCalculation(variableName, str);
			}
			if (value is bool boolValue)
			{
				// valueIfTrue and valueIfFalse are loaded before the call; loading again would resolve a %...% inside the value.
				if (boolValue)
				{
					await SetVariable(variableName, valueIfTrue, doNotLoadVariablesInValue: true);
				}
				else
				{
					await SetVariable(variableName, valueIfFalse, doNotLoadVariablesInValue: true);
				}
			}

			return new ProgramError($"Dont know what to do with {value} in SetVariableWithCondition");
		}

		[Description("Type should be c# object type, e.g. System.String, System.DateTime, etc. When undefined, set to System.Object")]
		public record VariableIfEmpty(string Name, object FirstValue, object ValueIfFirstIsEmpty, string Type);

		[Description(@"Set value on variables or a default value is value is empty. The trailing clause may be written as `, default is X`, `, or X if empty` or `?? X`, they all mean the same. Number can be represented with _, e.g. 100_000. A json object or array is the value itself, written as json, and never a string holding json: {{""ok"":true}} and NOT ""{{\""ok\"":true}}"". Written as a string the variable holds text, and reading a property off it, e.g. %lookup.ok%, finds nothing.  onlyIfValueIsSet can be define by user, null|""null""|""empty"" or value a user defines. Be carefull, there is difference between null and ""null"", to be ""null"" is must be defined by user.")]
		[Example(@"set %q% = %request.query.q%, or ""hello"" if empty", @"keyValues.key=""%q%"", value=[""%request.query.q%"", ""hello""]")]
		[Example(@"set %q% = %request.query.page% ?? 1", @"keyValues.key=""%page%"", value=[""%request.query.page%"", 1, ""System.Int64""]")]
		[Example(@"set %day% = %request.query.day%, default is """"", @"keyValues.key=""%day%"", value=[""%request.query.day%"", """"]")]
		[Example(@"set %goals% = %q.goals%, default is []", @"keyValues.key=""%goals%"", value=[""%q.goals%"", []]")]
		[Example(@"set %target% = %request.body.target%, default is ""#body""", @"keyValues.key=""%target%"", value=[""%request.body.target%"", ""#body""]")]
		private static readonly System.Text.RegularExpressions.Regex SettingOnlyRegex = new(@"^%Settings?\.(?<key>[A-Za-z0-9_]+)%$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

		public async Task SetValueOnVariablesOrDefaultIfValueIsEmpty([HandlesVariableAttribute] List<VariableIfEmpty> variables, [Description("true only when the step asks for a %variable% written in the value to be kept as literal text instead of being replaced with its value. false is the normal case")] bool doNotLoadVariablesInValue = false, bool keyIsDynamic = false, [Description("Almost always unset. Only when the step says the assignment is conditional on the current value, e.g. `set %x% = 1 only if it is not null`")] object? onlyIfValueIsNot = null)
		{
			foreach (var variable in variables)
			{
				object? value;
				// `%Settings.%name%%` is composed first, so its default holds like any other setting's.
				var settingMatch = variable.FirstValue is string text ? SettingOnlyRegex.Match(memoryStack.ComposeNames(text.Trim())) : System.Text.RegularExpressions.Match.Empty;
				if (settingMatch.Success)
				{
					// `set %d% = %Settings.X%, default is ""`: a missing setting is the default, the user is not asked for it
					value = settings.GetOrDefault<string?>(typeof(PLang.Services.SettingsService.Settings), settingMatch.Groups["key"].Value, null);
					if (value != null) SensitiveValues.Add(value);
				}
				else
				{
					value = (variable.FirstValue is string str && str.Contains("%")) ? memoryStack.LoadVariables(str) : variable.FirstValue;
				}
				var value2 = (variable.ValueIfFirstIsEmpty is string str2 && str2.Contains("%")) ? memoryStack.LoadVariables(str2) : variable.ValueIfFirstIsEmpty;

				var objectValue = memoryStack.GetObjectValue(variable.Name, false);
				object? val = !VariableHelper.IsEmpty(value) ? value : value2;

				if (variable.Type != "System.Object")
				{
					val = TypeHelper.ConvertToType(val, Type.GetType(variable.Type));
				}

				// val is already the value of the variables, not a step text: loading it again would resolve a %...% inside it.
				await SetVariable(variable.Name, val, doNotLoadVariablesInValue: true, keyIsDynamic, onlyIfValueIsNot);
			}
		}

		[Description("Append to variable. valueLocation=postfix|prefix seperatorLocation=end|start")]
		public async Task<object?> AppendToVariable([HandlesVariableAttribute] string key, [HandlesVariable] object? value = null, char seperator = '\n',
		string valueLocation = "postfix", string seperatorLocation = "end", bool shouldBeUnique = false, bool doNotLoadVariablesInValue = false)
		{
			if (value == null) return value;

			key = memoryStack.ComposeName(key);
			value = (doNotLoadVariablesInValue) ? value : memoryStack.LoadVariables(value);

			object? val = memoryStack.Get(key);
			if (val != null && val is string && (value is JObject || value is JProperty || value is JValue))
			{
				value = value.ToString();
			}

			if (val is string str && str.TrimStart().StartsWith("[") && str.TrimEnd().EndsWith("]"))
			{
				try
				{
					val = JArray.Parse(str.Trim());
				}
				catch { }
			}


			if ((val == null || val is string) && value is string)
			{
				if (val == null) val = "";

				string appendingValue = (seperatorLocation == "start") ? seperator.ToString() + value.ToString() : value.ToString() + seperator.ToString();
				val = (valueLocation == "postfix") ? val + appendingValue : appendingValue + val;
			}
			else if (val is JArray jArray)
			{
				if (value is not JArray)
				{
					if (value is string strValue)
					{
						jArray.Add(strValue);
					}
					else if (value is JObject jobj)
					{
						jArray.Merge(jobj);
					}
					else
					{
						jArray.Merge(JArray.FromObject(value));
					}
				}
				else
				{
					jArray.Add(value);
				}

				val = jArray;
			}
			else if (val is System.Collections.IList list)
			{
				if (!shouldBeUnique || (shouldBeUnique && !list.Contains(value)))
				{
					list.Add(value);
				}
			}
			else
			{
				if (val == null && value is IList)
				{
					val = value;
				}
				else
				{
					val = new List<object>();
					((List<object>)val).Add(value);
				}
				//throw new Exception("Cannot append to an object");
			}
			memoryStack.Put(key, val, goalStep: goalStep);
			return val;
		}

		public async Task<object> GetVariable([HandlesVariableAttribute] string key)
		{
			return memoryStack.Get(key);
		}


		public async Task RemoveVariables([HandlesVariableAttribute] string[] keys)
		{
			foreach (var key in keys)
			{
				memoryStack.Remove(memoryStack.ComposeName(key));
			}
		}


		[Description("Sets a value to %Settings.XXXX% variable")]
		public async Task SetSettingValue([HandlesVariableAttribute] string key, object value)
		{
			key = memoryStack.ComposeName(key);
			var settingKey = key.Substring(key.IndexOf('.') + 1).Replace("%", "");
			memoryStack.Put("Settings." + settingKey, value, goalStep: goalStep);
		}

		[Description("`set machine setting %Settings.XXXX% = value`: saves the setting for every app on this machine, e.g. an api key all apps share. An app's own %Settings.XXXX% is read before it. Only when the step, in whatever language it is written, says the setting is for the machine or computer; otherwise use SetSettingValue.")]
		[Example(@"set machine setting %Settings.ApiKey% = %key%", @"key=""%Settings.ApiKey%"", value=""%key%""")]
		[Example(@"set machine setting %Settings.Region% = ""eu""", @"key=""%Settings.Region%"", value=""eu""")]
		public async Task<IError?> SetMachineSettingValue([HandlesVariableAttribute] string key, object value)
		{
			key = memoryStack.ComposeName(key);
			var settingKey = key.Substring(key.IndexOf('.') + 1).Replace("%", "");
			// An empty value is no value, as in `set %Settings.X% = ...`.
			if (value == null || (value is string text && text.Length == 0) || (value is JValue { Type: JTokenType.Null }))
			{
				return new ProgramError($"%Settings.{settingKey}% was given no value, so it was not set.", goalStep,
					Key: PLang.Utils.MissingSettingsHelper.MissingSettingKey, StatusCode: 500);
			}
			SensitiveValues.Add(value);
			settings.SetMachine(settingKey, value);
			return null;
		}

		[Description("Sets a value to %Settings.XXXX% variable but only if it is not set before")]
		public async Task SetDefaultSettingValue([HandlesVariableAttribute] string key, object value)
		{
			key = memoryStack.ComposeName(key);
			var settingKey = key.Substring(key.IndexOf('.') + 1).Replace("%", "");
			var settingValue = settings.GetOrDefault(typeof(PLang.Services.SettingsService.Settings), settingKey, value);
			if (value == settingValue || settingValue == null || string.IsNullOrEmpty(settingValue.ToString()))
			{
				settings.Set(typeof(PLang.Services.SettingsService.Settings), settingKey, value);
			}
		}

		public async Task<string> ConvertToBase64([HandlesVariableAttribute] string key)
		{
			return Convert.ToBase64String(Encoding.UTF8.GetBytes(memoryStack.Get(key).ToString()));
		}

		public record ModifyDateTimeOperation(
	[Description("AddDays, AddMonths, AddYears, AddHours, AddMinutes, AddSeconds, AddMilliseconds, AddTicks")]
	string Method,

	[Description("For Add methods, use positive to add, negative to subtract")]
	object[] Parameters
);

		[Description("Applies one or more modifications to a DateTime.")]
		public record ModifyDateTimeParameters(
			DateTime DateTime,
			ModifyDateTimeOperation[] Operations,

			[Description("e.g. 'yyyy-MM-dd', 'HH:mm:ss'")]
	string? Format = null,

			[Description("e.g. 'en-US', 'is-IS'. Defaults to current culture")]
	string? CultureInfo = null
		);

		[Description("Modifies a DateTime by applying one or more operations.")]
		[Example("remove 1 day from %fromDate%, format 'yyyy-MM-dd'", "Operations=[{Method='AddDays', Parameters=[-1]}], Format='yyyy-MM-dd'")]
		[Example("add 3 months to %startDate%", "Operations=[{Method='AddMonths', Parameters=[3]}]")]
		[Example("subtract 2 hours from %timestamp%", "Operations=[{Method='AddHours', Parameters=[-2]}]")]
		[Example("remove 26 hours from %now%", "Operations=[{Method='AddHours', Parameters=[-26]}]")]
		[Example("set %date% as %now% but add one month then subtract 2 days", "Operations=[{Method='AddMonths', Parameters=[1]}, {Method='AddDays', Parameters=[-2]}]")]
		[Example("take %startDate%, add 1 year, add 6 months, subtract 1 day", "Operations=[{Method='AddYears', Parameters=[1]}, {Method='AddMonths', Parameters=[6]}, {Method='AddDays', Parameters=[-1]}]")]
		[Example("add %months% months then %days% days to %date%, format 'yyyy-MM-dd'", "Operations=[{Method='AddMonths', Parameters=[%months%]}, {Method='AddDays', Parameters=[%days%]}], Format='yyyy-MM-dd'")]
		public async Task<(object?, IError?)> ModifyDateTime(ModifyDateTimeParameters p)
		{
			var result = p.DateTime;

			foreach (var op in p.Operations)
			{
				var methods = typeof(DateTime).GetMethods().Where(m => m.Name == op.Method).ToArray();

				if (methods.Length == 0)
					return (null, new ProgramError($"DateTime method '{op.Method}' not found"));

				System.Reflection.MethodInfo? matchedMethod = null;
				object[]? convertedParams = null;

				foreach (var method in methods)
				{
					var methodParams = method.GetParameters();
					if (methodParams.Length != op.Parameters.Length)
						continue;

					convertedParams = new object[op.Parameters.Length];
					var allConverted = true;

					for (int i = 0; i < op.Parameters.Length; i++)
					{
						var converted = TypeHelper.ConvertToType(op.Parameters[i], methodParams[i].ParameterType);
						if (converted == null)
						{
							allConverted = false;
							break;
						}
						convertedParams[i] = converted;
					}

					if (allConverted)
					{
						matchedMethod = method;
						break;
					}
				}

				if (matchedMethod == null)
					return (null, new ProgramError($"Could not match parameters for DateTime method '{op.Method}'"));

				result = (DateTime)matchedMethod.Invoke(result, convertedParams);
			}

			if (p.Format == null)
				return (result, null);

			var culture = p.CultureInfo != null
				? System.Globalization.CultureInfo.GetCultureInfo(p.CultureInfo)
				: System.Globalization.CultureInfo.CurrentCulture;

			return (result.ToString(p.Format, culture), null);
		}


		public async Task<object?> TrimForLlm(object? obj, int maxItemCount = 30, int? maxItemLength = null, string? groupOn = null,
			int samplesPerGroup = 5, int listLimit = 50, int totalCharsLimit = 2000, bool formatJson = false)
		{
			if (obj == null) return null;

			JToken? json = obj as JToken;
			if (json == null)
			{
				try
				{
					json = JToken.FromObject(obj);
				}
				catch
				{
					return null;
				}
			}


			var resultList = new List<string>();
			var totalChars = 0;
			var formatting = (formatJson) ? Formatting.Indented : Formatting.None;

			if (json is JArray arr && !string.IsNullOrWhiteSpace(groupOn))
			{
				var groups = arr
					.OfType<JObject>()
					.Where(x => x.Properties().Any(p => string.Equals(p.Name, groupOn, StringComparison.OrdinalIgnoreCase)))
					.GroupBy(x =>
						x.Properties()
						 .FirstOrDefault(p => string.Equals(p.Name, groupOn, StringComparison.OrdinalIgnoreCase))?
						 .Value.ToString().Trim().ToLowerInvariant()
					);

				foreach (var group in groups)
				{
					foreach (var item in group.Take(samplesPerGroup))
					{
						var trimmed = TrimObject(item);
						var jsonStr = trimmed.ToString(Formatting.None);
						totalChars += Encoding.UTF8.GetByteCount(jsonStr);
						if (totalChars > totalCharsLimit)
							break;

						resultList.Add(trimmed.ToString());
					}

					if (totalChars > totalCharsLimit)
						break;
				}

				return resultList;
			}

			// fallback to old logic if not a group
			if (json is JArray flatArr)
			{
				foreach (var item in flatArr)
				{
					if (resultList.Count >= maxItemCount) break;

					if (item is JObject objItem)
					{
						var trimmed = TrimObject(objItem);
						totalChars += Encoding.UTF8.GetByteCount(trimmed.ToString(formatting));
						if (totalChars > totalCharsLimit) break;
						resultList.Add(trimmed.ToString());
					}
					else if (item is JValue objValue)
					{

						string value = objValue.ToString();
						if (value.Length > maxItemLength) value = value.MaxLength(maxItemLength.Value);
						resultList.Add(value);
					}
				}

				return resultList;
			}

			if (json is JObject singleObj)
			{
				var trimmed = TrimObject(singleObj);
				var jsonStr = trimmed.ToString(formatting);
				return jsonStr.Length > totalCharsLimit ? jsonStr.Substring(0, totalCharsLimit) + "..." : jsonStr;
			}

			return json;
		}

		private JObject TrimObject(JObject input)
		{
			var trimmed = new JObject();

			foreach (var prop in input.Properties())
			{
				var value = prop.Value;

				if (value.Type is JTokenType.String or JTokenType.Object or JTokenType.Array)
				{
					string strVal = value.ToString();
					trimmed[prop.Name] = strVal.Length > 100 ? strVal.Substring(0, 100) + "..." : strVal;
				}

				else
				{
					trimmed[prop.Name] = value;
				}
			}

			return trimmed;
		}

		public async Task<T?> GetSettings<T>(string key)
		{
			return settings.Get<T>(typeof(T), key, default(T), "");
		}
	}



}

