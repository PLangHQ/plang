using PLang.Attributes;
using PLang.Errors;
using PLang.Models;
using PLang.Modules.TerminalModule;
using System.ComponentModel;

namespace PLang.Modules.AppModule
{

	[Description("Start another plang app that is in a folder, e.g. `run app \"/app/bot\", on input call BotAsks, write to %bot%`. The app runs with that folder as its root and its own .db, and stays alive in the variable: `call goal Status in %bot%` runs its goals (that is the terminal module's CallGoalInProcess), `write \"hello\" to %bot%` sends it a message, `stop process %bot%` ends it. Not `drain app`, which stops the running process itself (EnvironmentModule).")]
	public class Program : BaseProgram
	{
		[Description("Start the app in appFolder and go on while it runs. Return it, so the step writes it to a variable. What the app asks (`ask user`, and access to a file it has not been given) calls the goal in onInput with %question%, and what that goal returns is the answer")]
		[Example("run app \"/app/bot\", on input call BotAsks, write to %bot%", "appFolder=\"/app/bot\", onInput=\"BotAsks\", ReturnValues = %bot%")]
		public async Task<(object? App, IError? Error)> RunApp(
			[Description("The folder of the app, e.g. \"/app/bot\" or \"bot\"")] string appFolder,
			[Description("The goal that answers what the app asks, `on input call X`")] GoalToCallInfo? onInput = null)
		{
			var terminal = GetProgramModule<TerminalModule.Program>();
			return await terminal.StartApp(appFolder, onInput);
		}
	}
}
