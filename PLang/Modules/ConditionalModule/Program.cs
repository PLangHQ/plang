using LightInject;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Attributes;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Models;
using PLang.Modules.DbModule;
using PLang.Modules.ThrowErrorModule;
using PLang.Runtime;
using PLang.Services.CompilerService;
using PLang.Services.OutputStream;
using PLang.Utils;
using System.Collections;
using System.ComponentModel;
using System.Reflection;
using static PLang.Modules.ConditionalModule.Builder;
using static PLang.Modules.ConditionalModule.ConditionEvaluator;
using static PLang.Runtime.Startup.ModuleLoader;
using static PLang.Services.CompilerService.CSharpCompiler;

namespace PLang.Modules.ConditionalModule
{
	[Description(@"if statement for the user intent. Example 1:'if %isValid% is true then call SomeGoal, else call OtherGoal', this condition would return true if %isValid% is true and call a goals on either conditions. Example 2:'if %address% is empty then', this would check if the %address% variable is empty and return true if it is, else false. Use when checking if file or directory exists. Prefer predefined methods in this module over SimpleCondition and CompoundCondition. 
if statement can throw an error, e.g. `if %isValid% is false, then throw error 'Not valid'`
A one line if that calls goals, `if %codeCount% >= 2 then call goal HandleOverLimit, else call goal IssueCodeNow`, sets goalToCallIfTrue to HandleOverLimit and goalToCallIfFalse to IssueCodeNow.

")]
	[Effect(Effects.None)]
	public class Program : BaseProgram
	{
		private readonly IEngine engine;
		private readonly IPseudoRuntime pseudoRuntime;
		private readonly IPLangFileSystem fileSystem;
		private readonly ILogger logger;
		private readonly IPLangContextAccessor contextAccessor;

		public Program(IEngine engine, IPseudoRuntime pseudoRuntime, IPLangFileSystem fileSystem, ILogger logger, IPLangContextAccessor contextAccessor) : base()
		{
			this.engine = engine;
			this.pseudoRuntime = pseudoRuntime;
			this.fileSystem = fileSystem;
			this.logger = logger;
			this.contextAccessor = contextAccessor;
		}

		[Description("For a step that says a file exists, e.g. `if file \"/data/x.json\" exists then`. For the negative form use FileNotExists.")]
		public async Task<(object?, IError?)> FileExists(string filePathOrVariableName, GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			string path = GetPath(filePathOrVariableName);
			var result = fileSystem.File.Exists(path);
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		// The negative test has its own method, as NotContainsString does: FileExists has no way to turn its answer
		// around, so a step saying `does not exist` that was built as FileExists ran its block when the file was there.
		[Description("For a step that says a file does NOT exist, e.g. `if file \"/data/x.json\" does not exist then`, `if file %path% is missing then`. For the positive form use FileExists.")]
		[Example("if file \"/config.json\" does not exist then", "filePathOrVariableName=\"/config.json\"")]
		public async Task<(object?, IError?)> FileNotExists(string filePathOrVariableName, GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			string path = GetPath(filePathOrVariableName);
			var result = !fileSystem.File.Exists(path);
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		public async Task<(object?, IError?)> IsBase64(string content, GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			bool result =	!string.IsNullOrWhiteSpace(content) && content.Length % 4 == 0 && Convert.TryFromBase64String(content, new byte[content.Length], out _);

			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		[Description("For a step that says a directory exists, e.g. `if directory \"/uploads\" exists then`. For the negative form use DirectoryNotExists.")]
		public async Task<(object?, IError?)> DirectoryExists(string dirPathOrVariableName, GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			var path = GetPath(dirPathOrVariableName);
			var result = fileSystem.Directory.Exists(path);
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		[Description("For a step that says a directory does NOT exist, e.g. `if directory \"/uploads\" does not exist then`, `if folder %dir% is missing then`. For the positive form use DirectoryExists.")]
		[Example("if directory \"/uploads\" does not exist then", "dirPathOrVariableName=\"/uploads\"")]
		public async Task<(object?, IError?)> DirectoryNotExists(string dirPathOrVariableName, GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			var path = GetPath(dirPathOrVariableName);
			var result = !fileSystem.Directory.Exists(path);
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}
		public async Task<(object?, IError?)> HasAccessToPath(string dirOrFilePathOrVariableName, GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			var path = GetPath(dirOrFilePathOrVariableName);
			var result = fileSystem.ValidatePath(path) != null;
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		[Description(@"One condition made of a value and an operator, for cases no dedicated method covers. When a dedicated method exists for the test, use that instead: IsEmpty for `is empty`, IsEqual for `==`, StartsWith for `starts with`, ContainsString for `contains`.
Operator: ==|!=|<|>|<=|>=|in|notIn|isEmpty|isNotEmpty|contains|notContains|startswith|notStartswith|endswith|notEndswith|indexOf|matches|notMatches. Equality is `==` (never a single `=`). A test written in the negative takes the negative operator and IsNot stays false, e.g. `does not contain` => notContains.
Logic: convert ""&&"" => ""AND"", ""||"" => ""OR""
A goal the step calls goes in goalToCallIfTrue (after `then`) and goalToCallIfFalse (after `else`), also when the whole if is written on one line. Never leave them out when the step says `call`.
"
)]
		[Example("if %codeCount% >= 2 then call goal HandleOverLimit, else call goal IssueCodeNow", @"condition={""Kind"":""Simple"",""LeftValue"":""%codeCount%"",""Operator"":"">="",""RightValue"":2}, goalToCallIfTrue={Name=""HandleOverLimit""}, goalToCallIfFalse={Name=""IssueCodeNow""}")]
		[Example("if %total% > 100 then call ApplyDiscount amount=%total%", @"condition={""Kind"":""Simple"",""LeftValue"":""%total%"",""Operator"":"">"",""RightValue"":100}, goalToCallIfTrue={Name=""ApplyDiscount"", Parameters={""amount"":""%total%""}}")]
		public async Task<(object? ReturnValue, IError? Error)> SimpleCondition(SimpleCondition condition, 
			GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			var result = ConditionEngine.Evaluate(condition);
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		[Description("Logic: AND|OR Operator: ==|!=|<|>|<=|>=|in|notIn|isEmpty|isNotEmpty|contains|notContains|startswith|notStartswith|endswith|notEndswith|indexOf|matches|notMatches. Equality is `==` (never a single `=`). A test written in the negative takes the negative operator and IsNot stays false, e.g. `is not empty` => isNotEmpty. A goal the step calls goes in goalToCallIfTrue (after `then`) and goalToCallIfFalse (after `else`), also when the whole if is written on one line.")]
		[Example("if %count% > 0 and %isValid% then call goal Process, else call goal Reject", @"condition={""Kind"":""Compound"",""Logic"":""AND"",""Conditions"":[...]}, goalToCallIfTrue={Name=""Process""}, goalToCallIfFalse={Name=""Reject""}")]
		public async Task<(object? ReturnValue, IError? Error)> CompoundCondition(CompoundCondition condition, 
			GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			var result = ConditionEngine.Evaluate(condition);
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}


		public async Task SetVariableWithCondition([HandlesVariableAttribute] string variableName, bool boolValue, object valueIfTrue, object valueIfFalse)
		{
			var program = GetProgramModule<Modules.VariableModule.Program>();
			if (boolValue)
			{
				await program.SetVariable(variableName, valueIfTrue);
			}
			else
			{
				await program.SetVariable(variableName, valueIfFalse);
			}
		}
		
		public async Task<(object?, IError?)> IsFalse(bool? item, GoalToCallInfo? goalToCallIfTrue = null,
			GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			if (item == null) { item = false; }
			item = !item;

			return await ExecuteResult(item.Value, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		public async Task<(object?, IError?)> IsSystemPath(string? path, GoalToCallInfo? goalToCallIfTrue = null,
			GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			bool result = false;
			if (!string.IsNullOrEmpty(path))
			{
				result = path.StartsWith(fileSystem.SystemDirectory);
			}
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		public async Task<(object?, IError?)> IsOsPath(string? path, GoalToCallInfo? goalToCallIfTrue = null,
			GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			bool result = false;
			if (!string.IsNullOrEmpty(path))
			{
				result = path.StartsWith(fileSystem.OsDirectory);
			}
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}


		public async Task<(object?, IError?)> IsTrue(bool? item, GoalToCallInfo? goalToCallIfTrue = null,
			GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			if (item == null) { item = false; }

			return await ExecuteResult(item.Value, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		public async Task<(object?, IError?)> IsMod(double leftValue, double modValue, double equalsValue, GoalToCallInfo? goalToCallIfTrue = null,
			GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			bool result = (leftValue % modValue == equalsValue);

			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}
		public async Task<(object?, IError?)> IsNotEmpty(object? item, GoalToCallInfo? goalToCallIfTrue = null,
			GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			var result = !IsEmptyCheck(item);

			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		[Description("Is a value empty or null, e.g. `if %question% is empty then`. This is the dedicated method for that test and is the one to use, rather than SimpleCondition with its isEmpty operator")]
		[Example("if %id% is empty then call Create, else call Update", @"item=%id%, goalTocallIfTrue={Name=""Create""}, goalToCallifFalse={Name=""Update""}")]
		[Example("if %name% is empty then throw", @"item=%name%, throwErrorOnTrue=...generate ErrorInfo")]
		public async Task<(object?, IError?)> IsEmpty(object? item, GoalToCallInfo? goalToCallIfTrue = null,
						GoalToCallInfo? goalToCallIfFalse = null,
						ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			var result = IsEmptyCheck(item);
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		[Description("example: `if %code% contains 123, 345 then ....`, `if %zip% is one of (223,333) then...`")]
		public async Task<(object?, IError?)> ContainsNumbers([Description("The value being tested, the left side of the comparison")] object? item, List<int> contains, GoalToCallInfo? goalToCallIfTrue = null,  GoalToCallInfo? goalToCallIfFalse = null, 
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			bool? result = null;
			if (item == null) result = false;
			if (item is int i)
			{
				result = contains.Any(p => p == i);
			}

			if (item is List<int> items)
			{
				result = contains.Any(p => items.Any(i => i == p));
			}

			if (result == null)
			{
				return (null, new ProgramError($"object is type of '{item?.GetType()}'. Not sure how I should find {contains} in it."));
			}

			return await ExecuteResult(result.Value, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);

		}

		[Description("isNot property reverse true to false, example: `if %name% contains \"john\" then`, `if %product% contains %title% then call goal DoProdudct`, `if %name% does not contain \"bill\"` (isNot=true)")]
		public async Task<(object?, IError?)> ContainsString([Description("The value being tested, the left side of the comparison, e.g. %name% in `if %name% contains \"john\"`")] object? item, [Description("What it is tested against, the right side, e.g. \"john\" in `if %name% contains \"john\"`")] string contains, [Description("true when the step negates the test, e.g. `does not contain`, `does not start with`, `is not`. false when the step states the test plainly")] bool isNot = false, GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			bool? result = null;
			if (item == null) result = false;

			if (item is string str)
			{
				result = str.Contains(contains.ToString());
			}
			if (item is JObject jObject)
			{
				result = jObject.ContainsKey(contains);
			} else if (item is JArray jArray)
			{
				result = jArray.Any(x => x.ToString().Contains(contains));
			}
			else if (item is IList list)
			{
				result = list.Contains(contains);
			} else if (item is IPlangComparer comparer)
			{
				result = comparer.Contains(contains);
			}

			if (isNot) result = !result;

			if (result != null)
			{
				return await ExecuteResult(result.Value, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
			}

			

			return (null, new ProgramError($"object is type of '{item?.GetType()}'. Not sure how I should find {contains} in it.{ErrorReporting.CreateIssueNotImplemented}"));
		}

		[Description("isNot property reverse true to false, example: `if %name% starts with \"john\" then`, `if %source% starts with \"t\" then call goal Track`, `if %name% does not start with \"bill\"` (isNot=true). Use ignoreCase=true to compare case insensitive.")]
		public async Task<(object?, IError?)> StartsWith([Description("The value being tested, the left side of the comparison, e.g. %path% in `if %path% starts with \"/\"`")] object? item, [Description("What it is tested against, the right side, e.g. \"/\" in `if %path% starts with \"/\"`")] string startsWith, [Description("true when the step negates the test, e.g. `does not contain`, `does not start with`, `is not`. false when the step states the test plainly")] bool isNot = false, [Description("true when letter case must not matter in the comparison. false unless the step asks for that")] bool ignoreCase = false,
			GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			bool? result = null;
			var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

			if (item == null) result = false;

			if (item is ObjectValue ov) item = ov.Value;

			if (item is string str)
			{
				result = str.StartsWith(startsWith, comparison);
			}
			else if (item is JValue jValue)
			{
				result = jValue.ToString().StartsWith(startsWith, comparison);
			}

			if (result == null)
			{
				return (null, new ProgramError($"object is type of '{item?.GetType()}'. Not sure how I should check if it starts with {startsWith}.{ErrorReporting.CreateIssueNotImplemented}"));
			}

			if (isNot) result = !result;

			return await ExecuteResult(result.Value, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		// A test written in the negative gets its own method, the way IsEmpty and IsNotEmpty
		// already do. The isNot flag above is a separate boolean the builder has to remember to
		// flip, and when it forgets the step means the opposite of what it says and nothing
		// notices. Measured inside a compound condition, that happened in a third of builds until
		// the negation moved into the name. The flags stay so what is already built keeps running.
		[Description("For a step that says the value does NOT contain something, e.g. `if %user.role% does not contain \"admin\" then`. For the positive form use ContainsString.")]
		[Example("if %tags% does not contain \"draft\" then", "item=\"%tags%\", contains=\"draft\"")]
		public async Task<(object?, IError?)> NotContainsString(
			[Description("The value being tested, the left side, e.g. %user.role% in `if %user.role% does not contain \"admin\"`")] object? item,
			[Description("What it is tested against, the right side, e.g. \"admin\"")] string contains,
			GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			return await ContainsString(item, contains, isNot: true, goalToCallIfTrue, goalToCallIfFalse,
				throwErrorOnTrue, throwErrorOnFalse);
		}

		[Description("For a step that says the value does NOT start with something, e.g. `if %goal% does not start with \"tests/\" then`. For the positive form use StartsWith.")]
		[Example("if %file% does not start with \"tmp/\" then", "item=\"%file%\", startsWith=\"tmp/\"")]
		public async Task<(object?, IError?)> NotStartsWith(
			[Description("The value being tested, the left side, e.g. %goal% in `if %goal% does not start with \"tests/\"`")] object? item,
			[Description("What it is tested against, the right side, e.g. \"tests/\"")] string startsWith,
			[Description("true when letter case must not matter. false unless the step asks for that")] bool ignoreCase = false,
			GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			return await StartsWith(item, startsWith, isNot: true, ignoreCase, goalToCallIfTrue,
				goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		// There was no EndsWith at all, so `if %path% ends with ".md" then` had to go through a
		// condition object, which the builder fills far less reliably than a named method.
		[Description("For a step that tests how a value ends, e.g. `if %path% ends with \".md\" then`. For the negative form use NotEndsWith.")]
		[Example("if %file% ends with \".csv\" then", "item=\"%file%\", endsWith=\".csv\"")]
		public async Task<(object?, IError?)> EndsWith(
			[Description("The value being tested, the left side, e.g. %path% in `if %path% ends with \".md\"`")] object? item,
			[Description("What it is tested against, the right side, e.g. \".md\"")] string endsWith,
			[Description("true when letter case must not matter. false unless the step asks for that")] bool ignoreCase = false,
			[Description("true when the step negates the test. Prefer the NotEndsWith method, which says it in its name")] bool isNot = false,
			GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
			if (item is ObjectValue ov) item = ov.Value;

			bool? result = null;
			if (item == null) result = false;
			else if (item is string str) result = str.EndsWith(endsWith, comparison);
			else if (item is JValue jValue) result = jValue.ToString().EndsWith(endsWith, comparison);

			if (result == null)
			{
				return (null, new ProgramError($"object is type of '{item?.GetType()}'. Not sure how I should check if it ends with {endsWith}.{ErrorReporting.CreateIssueNotImplemented}"));
			}

			if (isNot) result = !result;

			return await ExecuteResult(result.Value, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		[Description("For a step that says the value does NOT end with something, e.g. `if %path% does not end with \".md\" then`. For the positive form use EndsWith.")]
		[Example("if %file% does not end with \".tmp\" then", "item=\"%file%\", endsWith=\".tmp\"")]
		public async Task<(object?, IError?)> NotEndsWith(
			[Description("The value being tested, the left side, e.g. %path% in `if %path% does not end with \".md\"`")] object? item,
			[Description("What it is tested against, the right side, e.g. \".md\"")] string endsWith,
			[Description("true when letter case must not matter. false unless the step asks for that")] bool ignoreCase = false,
			GoalToCallInfo? goalToCallIfTrue = null, GoalToCallInfo? goalToCallIfFalse = null,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			return await EndsWith(item, endsWith, ignoreCase, isNot: true, goalToCallIfTrue,
				goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}

		private bool IsEmptyCheck(object? item)
		{
			if (item == null) return true;
			if (item is ObjectValue ov)
			{
				if (!ov.Initiated) return true;
				return ov.IsEmpty;
			}

			var result = false;

			if (item is string str)
			{
				result = string.IsNullOrWhiteSpace(str);
			}
			else if (item is IList)
			{
				result = ((IList)item).Count == 0;
			}
			else if (item is IDictionary)
			{
				result = ((IDictionary)item).Count == 0;
			}
			else
			{
				result = string.IsNullOrWhiteSpace(item.ToString());
			}
			return result;

		}
		public async Task<(object? Result, IError? Error)> IsNotEqual(object? item1, object? item2, GoalToCallInfo? goalToCallIfTrue = null,
			GoalToCallInfo? goalToCallIfFalse = null, [Description("true is the normal case, letter case does not matter. false only when the step asks for an exact, case sensitive comparison")] bool ignoreCase = true,
			ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			var result = !IsEqualInternal(item1, item2, ignoreCase);
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}
		[Description(@"Check if item equals(==) another object. 
`if %id% == 100 then call IsCorrectNumber, else DoSomeThingElse....` => IsCorrectNumber is goalToCallIfTrue, DoSomeThingElse is goalToCallIfFalse
`if %name% is 'john'....`
`if %zip equals 123....
")]
		public async Task<(object? Result, IError? Error)> IsEqual(object? item1, object? item2, GoalToCallInfo? goalToCallIfTrue = null,
		GoalToCallInfo? goalToCallIfFalse = null, [Description("true is the normal case, letter case does not matter. false only when the step asks for an exact, case sensitive comparison")] bool ignoreCase = true,
		ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{
			var result = IsEqualInternal(item1, item2, ignoreCase);
			return await ExecuteResult(result, goalToCallIfTrue, goalToCallIfFalse, throwErrorOnTrue, throwErrorOnFalse);
		}
		
		
		// "true" / "false" as text: compared with 1 or 0 (a sqlite bool column) it is a bool comparison.
		internal static bool IsBoolWord(object? value)
		{
			if (value is JValue jvalue) value = jvalue.Value;
			return value is string s && (s.Trim().Equals("true", StringComparison.OrdinalIgnoreCase) || s.Trim().Equals("false", StringComparison.OrdinalIgnoreCase));
		}

		internal static bool? AsBool(object? value)
		{
			if (value is JValue jvalue) value = jvalue.Value;
			switch (value)
			{
				case bool b: return b;
				case string s:
					s = s.Trim();
					if (s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1") return true;
					if (s.Equals("false", StringComparison.OrdinalIgnoreCase) || s == "0") return false;
					return null;
				case long or int or short or byte or sbyte or ulong or uint or ushort:
					var n = Convert.ToInt64(value);
					return n == 1 ? true : n == 0 ? false : null;
				case decimal or double or float:
					var d = Convert.ToDouble(value);
					return d == 1 ? true : d == 0 ? false : null;
				default: return null;
			}
		}

		internal bool IsEqualInternal(object? item1, object? item2, bool ignoreCase = true) {
			bool? result = null;
			if (item1 == item2) result = true;
			if (result == null && item1 != null && item1.Equals(item2)) result = true;

			// `%user.admin% != true`: a bool against "true" (the step's text) or 1 (a sqlite bool column) is a bool
			// comparison. It was compared as unlike types, so != true was true for an admin too.
			if (result == null && (item1 is bool || item2 is bool || IsBoolWord(item1) || IsBoolWord(item2)))
			{
				var b1 = AsBool(item1);
				var b2 = AsBool(item2);
				if (b1 != null && b2 != null) return b1 == b2;
			}

			if (result == null)
			{
				if (item1?.GetType() != item2?.GetType())
				{
					(item1, item2) = TypeHelper.TryConvertToMatchingType(item1, item2);
				}

				if (item1 is string && item2 is not string)
				{
					item2 = item2?.ToString() ?? string.Empty;
				}

				if (item1 is JToken jtoken1 && item2 is JToken jtoken2)
				{
					result = JToken.DeepEquals(jtoken1, jtoken2);
				} else if (item1 is string i1 && item2 is string i2)
				{
					StringComparison co = (ignoreCase) ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
					result = i1.Equals(i2, co);
				}
				else if (item1 is double double1 && item2 is double double2)
				{
					result = double1 == double2;
				}
				else if (item1 is int int1 && item2 is int int2)
				{
					result = int1 == int2;
				}
				else if (item1 is bool bool1 && item2 is bool bool2)
				{
					result = bool1 == bool2;
				}
				else
				{
					result = Equals(item1, item2);
				}
			}

			return result.Value;

		}


		/*
		[Description("The expression could be \"%data.count% > 1000\", \"true\", \"false\", \"%data% contains 'ble.com'\"")]
		public async Task<IError?> Evaluate(object data, string expression, GoalToCall? goalToCallIfTrue = null, Dictionary<string, object?>? parametersForGoalIfTrue = null, GoalToCall? goalToCallIfFalse = null, Dictionary<string, object?>? parametersForGoalIfFalse = null)
		{
			var cond = new Condition(expression);
			var result = false;
			if (data is JObject jobj)
			{
				result = cond.Evaluate(jobj);
			}
			if (data is JArray jarr)
			{
				result = cond.Evaluate(jarr);
			}
			return await ExecuteResult(result, goalToCallIfTrue, parametersForGoalIfTrue, goalToCallIfFalse, parametersForGoalIfFalse);
		}*/

		private static string NormalizeParameterName(string? name) =>
			(name ?? "").Trim().Trim('%').Replace('.', 'α').Replace('[', 'α').Replace(']', 'α');

		private static bool SameParameterName(string? buildName, string? codeName) =>
			string.Equals(NormalizeParameterName(buildName), NormalizeParameterName(codeName), StringComparison.OrdinalIgnoreCase);

		[Description("Choose RunInlineCode when no other method matches user intent. Implementation variable can be set to null.")]
		public async Task<(object?, IError?)> RunInlineCode([HandlesVariable] ConditionImplementationResponse implementation)
		{

			try
			{
				string dllName = goalStep.PrFileName.Replace(".pr", ".dll");
				Assembly? assembly = PLang.Modules.CodeModule.CompiledAssemblies.Load(Path.Join(Goal.AbsolutePrFolderPath, dllName));
				if (assembly == null)
				{
					return (null, new StepError($"Could not find {dllName}. Stopping execution for step {goalStep.Text}", goalStep));
				}
				Type? type = assembly.GetType(implementation.Namespace + "." + implementation.Name);
				if (type == null)
				{
					return (null, new StepError($"Could not find type {implementation.Name}. Stopping execution for step {goalStep.Text}", goalStep));
				}
				MethodInfo? method = type.GetMethod("ExecutePlangCode");
				if (method == null)
				{
					return (null, new StepError($"Method 'ExecutePlangCode' could not be found in {implementation.Name}. Stopping execution for step {goalStep.Text}", goalStep));
				}
				var parameters = method.GetParameters();

				var parametersObject = new List<object?>();
				foreach (var parameter in parameters)
				{
					var parameterType = parameter.ParameterType;
					if (parameterType.FullName == "PLang.SafeFileSystem.PLangFileSystem")
					{
						parametersObject.Add(fileSystem);
						continue;
					}

					// The builder writes a parameter's name as the C# parameter (code, userαid) or as the plang
					// variable (%code%, %user.id%); both name the same parameter.
					var inputParam = implementation.Parameters?.FirstOrDefault(p => SameParameterName(p.Name, parameter.Name));
					if (inputParam == null)
					{
						return (null, new StepError($"The code for this condition takes {parameter.Name}, and the build gives no value for it. Rebuild the step.", goalStep, "InlineCodeParameterMissing"));
					}
					var variableName = VariableHelper.IsVariable(inputParam.Value) ? inputParam.Value!.ToString() : inputParam.Name;
					parametersObject.Add(memoryStack.Get(variableName, parameterType));
				}
				logger.LogTrace("Parameters:{0}", parametersObject);

				// The first parameter is the instance you want to call the method on. For static methods, you should pass null.
				// The second parameter is an object array containing the arguments of the method.
				bool result = (bool?)method.Invoke(null, parametersObject.ToArray()) ?? false;

				return await ExecuteResult(result, implementation.GoalToCallOnTrue, implementation.GoalToCallOnFalse);

			}
			catch (Exception ex)
			{
				var engine = ((ServiceContainer)container).GetInstance<IEngine>();
				var error = await CodeExceptionHandler.GetError(engine, ex, implementation, goalStep, context);
				return (null, error);
			}

		}

		/// <summary>
		/// `if %x% is empty then end goal` is built with Type (or Key) EndGoal: it ends the goal the step is in (level 0), the
		/// same as an `end goal` step, and the goal that called it goes on. It was thrown as an error with key EndGoal, which
		/// is no end goal, so it stopped every goal up the call stack. Any other ErrorInfo is thrown.
		/// </summary>
		private async Task<IError?> ThrowOrEnd(ErrorInfo errorInfo, string defaultMessage)
		{
			var module = GetProgramModule<ThrowErrorModule.Program>();
			if (string.Equals(errorInfo.Type, "EndGoal", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(errorInfo.Key, "EndGoal", StringComparison.OrdinalIgnoreCase))
			{
				return await module.EndGoalExecution();
			}
			return await module.Throw(errorInfo.Message ?? defaultMessage, errorInfo.Type, errorInfo.StatusCode);
		}

		private async Task<(object?, IError?)> ExecuteResult(bool result, GoalToCallInfo? goalToCallOnTrue,
			GoalToCallInfo? goalToCallOnFalse, ErrorInfo? throwErrorOnTrue = null, ErrorInfo? throwErrorOnFalse = null)
		{

			Task<(IEngine, object? Variables, IError? error)>? task = null;
			GoalToCallInfo? goalToCall = null;
			Dictionary<string, object?>? parameters = new();

			if (result && goalToCallOnTrue != null)
			{
				if (VariableHelper.IsVariable(goalToCallOnTrue))
				{
					goalToCallOnTrue.Name = memoryStack.LoadVariables(goalToCallOnTrue.Name)?.ToString();
				}
				goalToCall = goalToCallOnTrue;
			}
			else if (!result && goalToCallOnFalse != null)
			{
				if (VariableHelper.IsVariable(goalToCallOnFalse))
				{
					goalToCallOnFalse.Name = memoryStack.LoadVariables(goalToCallOnFalse.Name)?.ToString();
				}
				goalToCall = goalToCallOnFalse;
			}

			object? returnVars = result;
			IError? error = null;
			if (goalToCall != null)
			{
				goalToCall.Parameters = memoryStack.LoadVariables(goalToCall.Parameters);

				task = pseudoRuntime.RunGoal(engine, contextAccessor, goal.RelativeAppStartupFolderPath, goalToCall, goal);
				if (task != null)
				{
					try
					{
						var taskExecuted = await task;

						returnVars = taskExecuted.Variables;
						error = taskExecuted.error;

						if (taskExecuted.error == null && taskExecuted.error is Return r)
						{
							return (r.ReturnVariables, null);
						}
						if (error != null) return (returnVars, error);

					}
					catch { }

					if (task.IsFaulted)
					{
						return (null, new ExceptionError(task.Exception, $"Error running {goalToCall} - {task.Exception.Message}", goal, goalStep, Key: task.Exception.GetType().FullName ?? "UnhandledError"));
					}
				}
			}
			
			if (result && throwErrorOnTrue != null)
			{
				return (returnVars, await ThrowOrEnd(throwErrorOnTrue, "Is empty"));
			}
			if (!result && throwErrorOnFalse != null)
			{
				return (returnVars, await ThrowOrEnd(throwErrorOnFalse, "Is not empty"));
			}
			var frame = context.CallStack.CurrentFrame;
			var nextStep = goalStep.NextStep;
			if (nextStep != null)
			{
				bool isIndent = (goalStep.Indent + 4 == nextStep.Indent);

				while (isIndent)
				{
					bool enabled = result && (goalStep.Indent + 4 == nextStep.Indent);
					nextStep.Execute = enabled;
					frame.SetStepEnabled(nextStep.Index, enabled);

					nextStep = nextStep.NextStep;
					if (nextStep == null) break;
					isIndent = (goalStep.Indent < nextStep.Indent);
				}
			}

			return (returnVars, error);
		}
	}
}

