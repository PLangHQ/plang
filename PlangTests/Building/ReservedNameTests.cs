using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PLang.Building;
using PLang.Building.Model;
using PLang.Models;
using PLang.Runtime;
using static PLang.Modules.BaseBuilder;
using ReturnValue = PLang.Modules.BaseBuilder.ReturnValue;

namespace PLangTests.Building
{
	[TestClass]
	public class ReservedNameTests
	{
		private static bool Reserved(string module, string function, List<Parameter> parameters, List<ReturnValue>? returns = null)
		{
			var step = new GoalStep { ModuleType = module };
			var generic = new GenericFunction("", function, parameters, returns);
			return InstructionBuilder.WrittenNames(step, generic).Any(MemoryStack.IsPredefined);
		}

		[TestMethod]
		public void SettingReturningAndPassingAReservedNameIsFound()
		{
			Assert.IsTrue(Reserved("PLang.Modules.VariableModule", "SetStringVariable", [new("System.String", "key", "%signature%")]));
			Assert.IsTrue(Reserved("PLang.Modules.DbModule", "Select", [], [new("object", "%Identity%")]));
			var goal = JObject.FromObject(new { Name = "Handle", Parameters = new Dictionary<string, object> { { "signature.name", "%x%" } } });
			Assert.IsTrue(Reserved("PLang.Modules.CallGoalModule", "RunGoal", [new(typeof(GoalToCallInfo).FullName!, "goalInfo", goal)]));
		}

		[TestMethod]
		public void ReadingAReservedNameIsNot()
		{
			Assert.IsFalse(Reserved("PLang.Modules.VariableModule", "SetStringVariable", [new("System.String", "key", "%user%"), new("System.String", "value", "%Identity%")]));
			var goal = JObject.FromObject(new { Name = "Handle", Parameters = new Dictionary<string, object> { { "user", "%signature%" } } });
			Assert.IsFalse(Reserved("PLang.Modules.CallGoalModule", "RunGoal", [new(typeof(GoalToCallInfo).FullName!, "goalInfo", goal)]));
		}
	}
}
