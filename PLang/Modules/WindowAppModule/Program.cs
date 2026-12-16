using PLang.Building.Parsers;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.Services.OutputStream;
using PLang.Services.OutputStream.Sinks;
using System.ComponentModel;

namespace PLang.Modules.WindowAppModule
{

	public class Program : BaseProgram
	{
		private readonly IPseudoRuntime pseudoRuntime;
		private readonly IEngine engine;
		public Program(IPseudoRuntime pseudoRuntime, IEngine engine) : base()
		{
			this.pseudoRuntime = pseudoRuntime;
			this.engine = engine;
		}

		[Description("goalName is required. It is one word. Example: call !NameOfGoal, run !Google.Search. Do not use the names in your response unless defined by user. Under plang (not plangw) the goal runs without a form and the app is kept running until `end app`, so the app needs no `start listening on stdio` to stay open")]
		public async Task<IError?> RunWindowApp(GoalToCallInfo goalName, 
			int width = 800, int height = 450, string? iconPath = null, string windowTitle = "plang")
		{
			// plangw has a form of its own to set up. Under plang the window is drawn by whoever started the app (the
			// desktop, a browser), so the goal runs without a form and the app is kept alive for it.
			var os = context.UserSink as AppOutputSink;
			if (os != null)
			{
				os.IForm.SetTitle(windowTitle);
				os.IForm.SetSize(width, height);
				if (iconPath != null) os.IForm.SetIcon(iconPath);
			}

			var result = await pseudoRuntime.RunGoal(engine, contextAccessor, Path.DirectorySeparatorChar.ToString(), goalName, Goal);
			if (os != null)
			{
				os.IForm.Visible = true;
			}
			else if (result.Error == null)
			{
				KeepAlive(this, KeepAliveKind, windowTitle);
			}
			return result.Error;
		}

		/// <summary>The KeepAliveRegistry kind of a window app that runs without a form of its own; it ends with `end app`.</summary>
		public const string KeepAliveKind = "WindowApp";



	}

}

