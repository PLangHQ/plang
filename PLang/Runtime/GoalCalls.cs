using PLang.Building.Model;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Utils;

namespace PLang.Runtime
{
	/// <summary>
	/// Where a call from another program runs: the app's root engine, and the goal and step that started listening.
	/// </summary>
	public record GoalCallScope(IPseudoRuntime PseudoRuntime, IEngine Engine, IPLangContextAccessor ContextAccessor, string RootPath, Goal? CallingGoal, GoalStep? CallingStep);

	/// <summary>
	/// A request from another program (a caller on a named pipe, an iroh peer, an app that started this one) to run a goal:
	/// the goal to run and the parameters it is given. How the request arrived and how the answer goes back is not known
	/// here; each transport reads the request, checks who sent it, and sends what comes back.
	/// </summary>
	public static class GoalCalls
	{
		public const string RequestParameter = "request";

		/// <summary>
		/// Runs the request: onIncoming first, which declines by throwing an error (403), then the goal, which gets the
		/// parameters, %Identity% and extraParameters. The call runs on a context of its own, as an external run whose
		/// identity is the one given. gateParameters are added to what the gate is given besides %Identity% and %request%.
		/// </summary>
		public static async Task<(object? Value, IError? Error)> Handle(GoalCallScope scope, GoalToCallInfo onIncoming, string goal, Dictionary<string, object?> parameters,
			object? identity, Dictionary<string, object?>? gateParameters = null, Dictionary<string, object?>? extraParameters = null)
		{
			IncomingCall.UseContext(scope.Engine, scope.ContextAccessor, scope.CallingGoal, scope.CallingStep);
			using var origin = RunOrigin.External(identity?.ToString());

			var declined = await Gate(scope, onIncoming, goal, parameters, gateParameters);
			if (declined != null) return (null, declined);

			return await Run(scope, goal, parameters, extraParameters);
		}

		/// <summary>
		/// The goal that decides whether the request is allowed. It gets %Identity% and %request% (%request.goal% and
		/// %request.parameters%, and what requestExtras adds, such as the files of a command). Null when it allows the
		/// request, otherwise the 403 error that declines it.
		/// </summary>
		public static async Task<IError?> Gate(GoalCallScope scope, GoalToCallInfo onIncoming, string goal, Dictionary<string, object?> parameters,
			Dictionary<string, object?>? gateParameters = null, Dictionary<string, object?>? requestExtras = null)
		{
			// Names are case-insensitive: with `seq` and `SEQ` both sent, the gate would check one and the goal get the other.
			var twice = parameters.Keys.GroupBy(VariableHelper.Clean, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
			if (twice != null)
			{
				return new ProgramError($"Declined: the parameter {twice.Key} is sent more than once", scope.CallingStep, null, Key: "DuplicateParameter", StatusCode: 403);
			}

			var request = new Dictionary<string, object?> { ["goal"] = goal, ["parameters"] = new Dictionary<string, object?>(parameters) };
			foreach (var (key, value) in requestExtras ?? []) request[key] = value;

			var gate = new Dictionary<string, object?>(onIncoming.Parameters ?? new())
			{
				[RequestParameter] = request
			};
			foreach (var (key, value) in gateParameters ?? []) gate[key] = value;

			var allowed = await scope.PseudoRuntime.RunGoal(scope.Engine, scope.ContextAccessor, scope.RootPath, new GoalToCallInfo(onIncoming.Name, gate));
			if (allowed.Error != null && allowed.Error is not Return)
			{
				return new ProgramError("Declined: " + allowed.Error.Message, scope.CallingStep, null, Key: allowed.Error.Key, StatusCode: 403);
			}
			return null;
		}

		/// <summary>
		/// Whether a parameter another program sent becomes a variable of the goal. A caller sets only variables of the call:
		/// not a setting (%Settings.x% is written to the database) and not a system variable (%!x%, the environment's %!env.x%
		/// among them). What is left out stays readable in %request.parameters% of the gate.
		/// </summary>
		public static bool IsCallerVariable(string name)
		{
			var root = VariableHelper.Clean(name).Trim().Split('.', '[')[0].Trim();
			return !root.StartsWith('!') && !root.Equals("Settings", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>Runs the requested goal with the parameters and %Identity%. What it returns is the value.</summary>
		public static async Task<(object? Value, IError? Error)> Run(GoalCallScope scope, string goal, Dictionary<string, object?> parameters,
			Dictionary<string, object?>? extraParameters = null)
		{
			var goalParameters = parameters.Where(p => IsCallerVariable(p.Key)).ToDictionary(p => p.Key, p => p.Value);
			foreach (var (key, value) in extraParameters ?? []) goalParameters[key] = value;

			// The requested goal is the first of its run; not the gate, whose errors always decline.
			var context = scope.ContextAccessor.Current;
			context.RunStartDepth = context.CallStack.Depth;
			var ran = await scope.PseudoRuntime.RunGoal(scope.Engine, scope.ContextAccessor, scope.RootPath, new GoalToCallInfo(goal, goalParameters));
			if (ran.Error is Return ret) return (IncomingCall.ReturnValue(ret), null);
			if (ran.Error != null) return (null, ran.Error);
			return (null, null);
		}
	}
}
