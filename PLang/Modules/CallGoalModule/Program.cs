using PLang.Attributes;
using PLang.Building.Parsers;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.SafeFileSystem;
using PLang.Services.AppsRepository;
using PLang.Utils;
using System.ComponentModel;

namespace PLang.Modules.CallGoalModule
{
	
	[Description("Call a Goal of this app, e.g. `call goal Process`, `call Visits`. NEVER when the goal name is followed by `in %variable%` (also `in %!app.name%`) or `in parent`, as in `call goal Ask in %!app.screen%, question: \"ok?\"` or `call goal Status in parent`: that goal is in another app and the step is the terminal module (CallGoalInProcess), whatever the goal and its parameters are named. Otherwise a step that starts with `call goal X` or `call X` belongs here whatever the goal X is named: `call goal ShowError message=\"...\"` runs the goal ShowError with the parameter message, it does not throw or show an error itself")]
	[Effect(Effects.None)]
	public class Program(IPseudoRuntime pseudoRuntime, IEngine engine, PrParser prParser, IPLangContextAccessor contextAccessor) : BaseProgram()
	{
		public PLangContext Context { get { return context; } }
		
		[Description("Call/Runs a goal. If backward slash(\\) is used by user, change to forward slash(/)")]
		[Example("call goal Process %name%", @"GoalToCallInfo.Name=Process, GoalToCallInfo.Parameters={""name"":""%name%""}")]
		[Example("call goal ShowError message=\"Code not found\"", @"GoalToCallInfo.Name=ShowError, GoalToCallInfo.Parameters={""message"":""Code not found""}")]
		public async Task<(object? Return, IError? Error)> RunGoal(GoalToCallInfo goalInfo, bool waitForExecution = true,
			int delayWhenNotWaitingInMilliseconds = 50, uint waitForXMillisecondsBeforeRunningGoal = 0, bool keepMemoryStackOnAsync = false, 
			bool isolated = false, bool disableSystemGoals = false, bool onlyExplicitReturn = false)
		{
			try
			{
				string path = (goal != null) ? goal.RelativeAppStartupFolderPath : "/";
				int indent = (goalStep == null) ? 0 : goalStep.Indent;

				var result = await pseudoRuntime.RunGoal(engine, contextAccessor, path, goalInfo, goal,
						waitForExecution, delayWhenNotWaitingInMilliseconds, waitForXMillisecondsBeforeRunningGoal, indent, keepMemoryStackOnAsync, isolated, disableSystemGoals);

				if (result.Error is Return ret)
				{
					return (ret.ReturnVariables, null);
				}

				// A goal that never says return still hands back the variables of its last step, so a
				// callback that merely logged something would replace a tool result with an affected
				// row count. A caller that wants only what the goal explicitly returned asks for that.
				if (onlyExplicitReturn) return (null, result.Error);

				/*
				if (result.error is EndGoal endGoal && (goal == null || GoalHelper.IsPartOfCallStack(goal, endGoal)) && endGoal.Levels == 0)
				{
					return (result.Variables, null);
				}*/

				return (result.Variables, result.Error);
			} catch (Exception ex)
			{
				Console.WriteLine("RunGoal:" + ex.ToString());
				throw;
			}

		}

		/// <summary>Calls the goal of an event with variables of its own: events come close together and run side by side.</summary>
		internal async Task<IError?> RunEventGoal(GoalToCallInfo goalInfo)
		{
			string path = (goal != null) ? goal.RelativeAppStartupFolderPath : "/";
			var result = await pseudoRuntime.RunGoal(engine, contextAccessor, path, goalInfo, goal, isolated: true, ownVariables: true);
			return result.Error is Return ? null : result.Error;
		}

		/*
		private void ValidateAppInstall(string goalToRun)
		{
			if (string.IsNullOrEmpty(goalToRun)) return;
			if (!goalToRun.Contains("apps")) return;

			goalToRun = goalToRun.AdjustPathToOs().Replace("!", "");

			string appName = GoalHelper.GetAppName(goalToRun);
			string goalName = GoalHelper.GetGoalPath(goalToRun);

			string buildPath = fileSystem.Path.Join(fileSystem.Path.DirectorySeparatorChar.ToString(), "apps", appName, ".build", goalName);
			var goal = prParser.GetAllGoals().FirstOrDefault(p => p.RelativePrFolderPath.ToLower() == buildPath.ToLower());
			if (goal != null) return;

			appsRepository.InstallApp(appName);


		}*/


	}


}

