using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Building.Model;
using PLang.Models;
using PLang.Utils;

namespace PLang.Building
{
	/// <summary>
	/// What a step was built into, on one line, so a wrong build is seen when it happens:
	/// <c>3: run 'nmcli', write to %saved% → Terminal.Run(appExecutableName: "nmcli") → %saved%, on error call NoneSaved</c>.
	/// Read from the built function and the step, so variables stand as written and no value of theirs is shown.
	/// </summary>
	public static class StepSummary
	{
		private const int MaxText = 60;
		private const int MaxValue = 80;

		public static string Describe(GoalStep step, Instruction instruction)
		{
			var function = instruction.Function;
			var module = step.ModuleType.Replace("PLang.Modules.", "");
			if (module.EndsWith("Module")) module = module[..^"Module".Length];

			var defaults = Defaults(step.ModuleType, function.Name);
			var parameters = (function.Parameters ?? [])
				.Where(p => !(defaults.TryGetValue(p.Name, out var usual) && usual == Value(p.Value)))
				.Select(p => (p.Name, Value: Value(p.Value)))
				.Where(p => p.Value != null)
				.Select(p => $"{p.Name}: {p.Value}");

			var line = $"{step.LineNumber}: {OneLine(step.Text, MaxText)} → {module}.{function.Name}({string.Join(", ", parameters)})";

			var returns = function.ReturnValues?.Select(r => $"%{r.VariableName.Trim('%')}%").ToList();
			if (returns?.Count > 0) line += " → " + string.Join(", ", returns);

			foreach (var handler in step.ErrorHandlers ?? []) line += ", " + Describe(handler);

			return line;
		}

		private static string Describe(ErrorHandler handler)
		{
			var text = "on error";
			if (!string.IsNullOrEmpty(handler.Key)) text += $" key={handler.Key}";
			if (handler.StatusCode != null) text += $" status={handler.StatusCode}";
			if (!string.IsNullOrEmpty(handler.Message)) text += $" message={OneLine(handler.Message, MaxValue)}";

			List<string> actions = new();
			if (!string.IsNullOrEmpty(handler.GoalToCall?.Name)) actions.Add($"call {handler.GoalToCall.Name}");
			if (handler.RetryHandler != null) actions.Add($"retry {handler.RetryHandler.RetryCount}");
			if (handler.IgnoreError) actions.Add("ignore");

			return actions.Count == 0 ? text : $"{text} {string.Join(" ", actions)}";
		}

		// The parameters that have a default and what it looks like, so one built with its default is not listed.
		private static Dictionary<string, string?> Defaults(string moduleType, string functionName)
		{
			var method = typeof(StepSummary).Assembly.GetType(moduleType + ".Program")?.GetMethods().FirstOrDefault(m => m.Name == functionName);
			return method?.GetParameters().Where(p => p.HasDefaultValue && p.DefaultValue != null)
				.ToDictionary(p => p.Name!, p => Value(p.DefaultValue)) ?? new();
		}

		// A message (`write out`, `ask user`) is its content, with where it goes when that is not the user.
		private static string? Message(JObject message, string content)
		{
			var text = Value(content);
			foreach (var (name, usual) in new[] { ("Actor", "user"), ("Channel", "default"), ("Level", "info") })
			{
				var value = message.GetValue(name, StringComparison.OrdinalIgnoreCase)?.ToString();
				if (!string.IsNullOrEmpty(value) && !value.Equals(usual, StringComparison.OrdinalIgnoreCase)) text += $" {name.ToLowerInvariant()}={value}";
			}
			return text;
		}

		// Null for a parameter without a value. A goal to call is shown by its name.
		private static string? Value(object? value)
		{
			if (value == null) return null;
			if (value is string text) return text == "" ? null : OneLine(IsVariable(text) ? text : $"\"{text}\"", MaxValue);
			if (value is GoalToCallInfo goal) return string.IsNullOrEmpty(goal.Name) ? null : goal.Name;

			var token = value as JToken ?? JToken.FromObject(value);
			if (token.Type == JTokenType.Null) return null;
			if (token.Type == JTokenType.String) return Value(token.Value<string>());
			if (token is JContainer { Count: 0 }) return null;
			if (token is JObject obj && obj.GetValue("Name", StringComparison.OrdinalIgnoreCase) is JValue name
				&& obj.Properties().All(p => p.Name is "Name" or "Parameters" or "Path"))
			{
				return Value(name.Value);
			}
			if (token is JObject message && message.ContainsKey("Kind") && message.GetValue("Content") is JValue { Value: string content })
			{
				return Message(message, content);
			}
			return OneLine(token.ToString(Formatting.None), MaxValue);
		}

		private static bool IsVariable(string text) => text.Length > 2 && text.StartsWith('%') && text.EndsWith('%') && text.IndexOf('%', 1) == text.Length - 1;

		private static string OneLine(string text, int length) => text.Trim().ReplaceLineEndings(" ").MaxLength(length, "...");
	}
}
