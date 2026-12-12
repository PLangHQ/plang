using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PLang.Modules.ConditionalModule;
using static PLang.Modules.ConditionalModule.ConditionEvaluator;
using Condition = PLang.Modules.ConditionalModule.ConditionEvaluator.Condition;

namespace PLangTests.Modules.ConditionalModule
{
	[TestClass]
	public class InListTests
	{
		[DataTestMethod]
		[DataRow("Health", "in", true)]
		[DataRow("Other", "in", false)]
		[DataRow("Health", "notin", false)]
		[DataRow("Other", "notin", true)]
		public void AValueAgainstAListWrittenInTheStep(string value, string op, bool expected)
		{
			// The list as it arrives from a built step: json.
			var condition = new Condition { Kind = ConditionKind.Simple, LeftValue = value, Operator = op, RightValue = JArray.Parse("[\"Health\",\"Pair\"]") };

			Assert.AreEqual(expected, ConditionEngine.Evaluate(condition));
		}
	}
}
