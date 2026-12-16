using PLang.Errors;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using System.ComponentModel;

namespace PLang.Modules.WindowAppModule
{

	public class Program : BaseProgram
	{
		/// <summary>The KeepAliveRegistry kind of a window app; it ends with `end app`.</summary>
		public const string KeepAliveKind = "WindowApp";

		private readonly IPseudoRuntime pseudoRuntime;
		private readonly IEngine engine;
		public Program(IPseudoRuntime pseudoRuntime, IEngine engine) : base()
		{
			this.pseudoRuntime = pseudoRuntime;
			this.engine = engine;
		}

		[Description("goalName is required. It is one word. Example: call !NameOfGoal, run !Google.Search. Do not use the names in your response unless defined by user. The window is drawn by whoever started the app (the desktop, a browser); the goal runs and the app is kept running until `end app`, so the app needs no `start listening on stdio` to stay open")]
		public async Task<IError?> RunWindowApp(GoalToCallInfo goalName,
			int width = 800, int height = 450, string? iconPath = null, string windowTitle = "plang")
		{
			var result = await pseudoRuntime.RunGoal(engine, contextAccessor, Path.DirectorySeparatorChar.ToString(), goalName, Goal);
			if (result.Error == null)
			{
				KeepAlive(this, KeepAliveKind, windowTitle);
			}
			return result.Error;
		}
	}

}
