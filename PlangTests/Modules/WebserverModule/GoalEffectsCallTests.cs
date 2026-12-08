using Microsoft.VisualStudio.TestTools.UnitTesting;
using PLang.Building.Model;
using PLang.Modules.WebserverModule;

namespace PLangTests.Modules.WebserverModule
{
	[TestClass]
	public class GoalEffectsCallTests
	{
		private readonly List<string> files = new();

		[TestCleanup]
		public void Cleanup() => files.ForEach(File.Delete);

		private Goal GoalWithStep(string name, string module, string function, string parameters)
		{
			var path = Path.Join(Path.GetTempPath(), Guid.NewGuid() + ".pr");
			File.WriteAllText(path, $"{{\"ModuleType\": \"PLang.Modules.{module}\", \"Function\": {{\"Name\": \"{function}\", \"Parameters\": [{parameters}]}}}}");
			files.Add(path);
			return new Goal { GoalName = name, RelativePrPath = name, GoalSteps = new() { new() { AbsolutePrFilePath = path } } };
		}

		private Goal Caller(string goalPath) => GoalWithStep("Caller", "CallGoalModule", "RunGoal",
			$"{{\"Type\": \"PLang.Models.GoalToCallInfo\", \"Name\": \"goalInfo\", \"Value\": {{\"Name\": \"Write\", \"Path\": \"{goalPath}\"}}}}");

		private Goal Writer() => GoalWithStep("Write", "FileModule", "WriteToFile", "");

		[TestMethod]
		public void WrongPath_IsFollowedByName()
		{
			var writer = Writer();
			var effects = new GoalEffects(_ => null, (_, _) => null, (_, name) => name == "Write" ? writer : null);

			Assert.AreEqual("changes data", effects.Analyze(Caller("no/such.pr")).Tag());
		}

		[TestMethod]
		public void CallThatCannotBeFound_IsUnknown()
		{
			var effects = new GoalEffects(_ => null, (_, _) => null, (_, _) => null);

			Assert.AreEqual("unknown", effects.Analyze(Caller("no/such.pr")).Tag());
		}
	}
}
