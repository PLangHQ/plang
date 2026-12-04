using PLang.Building.Model;
using PLang.Errors;
using PLang.Interfaces;

namespace PLang.Runtime
{
	/// <summary>
	/// A goal another program asked this app to run (an iroh peer, a caller on a named pipe).
	/// </summary>
	public static class IncomingCall
	{
		/// <summary>
		/// The call runs on a context of its own, on the app's root engine. Not on the context of the step that listened: that
		/// may be a "dont wait" or scheduled run whose context is gone when the next call comes, and every call was then declined
		/// with "No frame on CallStack".
		/// </summary>
		public static void UseContext(IEngine engine, IPLangContextAccessor contextAccessor, Goal? callingGoal, GoalStep? callingStep)
		{
			var context = new PLangContext(MemoryStack.New(engine.Container, engine), engine, ExecutionMode.Console);
			context.CallingStep = callingStep;
			if (callingGoal != null) context.CallStack.EnterGoal(callingGoal);
			contextAccessor.Current = context;
		}

		/// <summary>What the goal returned: nothing, its one value, or its values by name.</summary>
		public static object? ReturnValue(Return ret)
		{
			var values = ret.ReturnVariables;
			if (values == null || values.Count == 0) return null;
			if (values.Count == 1) return values[0].Value;
			return values.ToDictionary(p => p.Name, p => p.Value);
		}

		public static IEngine RootEngine(IEngine engine)
		{
			while (engine.ParentEngine != null) engine = engine.ParentEngine;
			return engine;
		}
	}
}
