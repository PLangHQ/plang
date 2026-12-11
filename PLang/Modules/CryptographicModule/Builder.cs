using PLang.Building.Model;
using PLang.Errors;
using PLang.Errors.Builder;
using PLang.Interfaces;

namespace PLang.Modules.CryptographicModule
{
	public class Builder : BaseBuilder
    {
		ModuleSettings moduleSettings;
		public Builder(ISettings settings)
		{
			moduleSettings = new ModuleSettings(settings);
		}
		public override async Task<(Instruction?, IBuilderError?)> Build(GoalStep step, IBuilderError? previousBuildError = null)
		{
			string names = string.Join(", ", moduleSettings.GetSecrets().Select(p => p.Name));
			AppendToAssistantCommand($"Bearer token names are: {names}");
			return await base.Build(step, previousBuildError);
		}

		private static readonly string[] TextParameters = ["variable", "input", "text"];

		/// <summary>
		/// A text written in quotes in the step (`hash "abc" with sha256`) is the text between the quotes. Built with the quotes in
		/// the value, the hash is of another text than the step's, and the same text in a variable gives another hash.
		/// </summary>
		public async Task<(Instruction, IBuilderError?)> BuilderValidate(GoalStep step, Instruction instruction, IGenericFunction gf)
		{
			foreach (var parameter in gf.Parameters ?? [])
			{
				if (!TextParameters.Contains(parameter.Name, StringComparer.OrdinalIgnoreCase)) continue;
				var value = parameter.Value?.ToString();
				if (value == null || value.Length < 2 || value[0] != '"' || value[^1] != '"') continue;
				if (!step.Text.Contains(value, StringComparison.Ordinal)) continue;

				return (instruction, new StepBuilderError($"{parameter.Name} is {value} with the quotes of the step. The text is what is between the quotes: {value.Trim('"')}", step,
					FixSuggestion: $"Set {parameter.Name} to {value.Trim('"')} without the quotes"));
			}
			return (instruction, null);
		}

	}
}

