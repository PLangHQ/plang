using Microsoft.VisualStudio.TestTools.UnitTesting;
using PLang.Building.Model;
using static PLang.Modules.DbModule.Program;

namespace PLang.Modules.DbModule.Tests
{
	// A sql parameter must not hold the name of the step's %variable% as its value.
	[TestClass]
	public class VariableAsTextTests
	{
		[TestMethod]
		[DataRow("select * from mandate where user=%Identity%, write to %m%", "Identity", true)]
		[DataRow("select * from mandate where id=%id%, write to %m%", "id", true)]
		[DataRow("select * from mandate where key=%mandateKey%, write to %m%", "%mandateKey%", false)]
		[DataRow("select * from mandate where state='open' and user=%open%, write to %m%", "open", false)]
		[DataRow("select * from mandate where state = open and x=%open%, write to %m%", "open", false)]
		public void Value(string text, string value, bool refused)
		{
			var step = new GoalStep { Text = text };

			Assert.AreEqual(refused, Builder.VariableAsText(step, [new ParameterInfo("System.String", "@p", value)]) != null);
		}
	}
}
