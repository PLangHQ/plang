using NJsonSchema.Validation;
using PLang.Errors;
using PLang.Errors.Builder;
using PLang.Events.Types;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Runtime;

namespace PLang.Utils
{
	public class MissingSettingsHelper
	{

		public static async Task<IError?> Handle(IEngine engine, PLangContext context, IEnumerable<IError> missingSettings)
		{
			if (!missingSettings.Any()) return null;

			// todo: this needs to be refactored, it has multiple missingSettings if same key 
			// is requested in same error.
			List<string> asked = new();			
			foreach (var missing in missingSettings)
			{
				if (asked.Contains(missing.Message)) continue;
				asked.Add(missing.Message);

				var error = await HandleMissingSetting(engine, context, (MissingSettingsException)missing.Exception);
				if (error != null) return error;
								
			}
			return null;
		}

		public static async Task<IError?> HandleMissingSetting(IEngine engine, PLangContext context, MissingSettingsException missing)
		{
			// Nobody answers a question on the console of a server: asked in a web request (or a scheduled or "dont wait"
			// run), the ask waited for a line on stdin that never came, and every request hung until the client gave up.
			// The run fails with an error naming the setting instead, which the app's error handler gets.
			if (AskUser.IsNotInteractive(context))
			{
				return Missing(missing, "It is asked for only when the app runs at a terminal; give it a value before the app serves requests, e.g. run the app once at a terminal and answer.");
			}

			(var answer, var error) = await AskUser.GetAnswer(engine, context, missing.Message);
			if (error != null)
			{
				// The missing setting is what the app can act on (an event sets it and retries); why asking failed is kept with it.
				var missingError = Missing(missing, "Asking for it failed.");
				missingError.ErrorChain.Add(error);
				return missingError;
			}

			// An empty answer is not a value: saved, it was read as the setting and never asked for again.
			if (answer == null || string.IsNullOrWhiteSpace(answer.ToString()))
			{
				return Missing(missing, "The answer was empty.");
			}

			error = await missing.InvokeCallback(answer);
			if (error != null) return error;
			return null;
		}

		public const string MissingSettingKey = "MissingSetting";

		private static Error Missing(MissingSettingsException missing, string reason)
		{
			var name = missing.Key.Contains('.') ? missing.Key.Substring(missing.Key.IndexOf('.') + 1) : missing.Key;
			var howToSet = missing.CallingType == typeof(PLang.Services.SettingsService.Settings) ? $" Set it with `set %Settings.{name}% = ...`." : "";
			return new Error($"The setting {name} has no value ({missing.Message}). {reason}{howToSet}",
				Key: MissingSettingKey, StatusCode: 500);
		}
	}
}
