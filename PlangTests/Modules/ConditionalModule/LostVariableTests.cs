using Microsoft.VisualStudio.TestTools.UnitTesting;
using static PLang.Modules.BaseBuilder;

namespace PLang.Modules.ConditionalModule.Tests
{
	// A condition on a %variable% must not be built from constants alone.
	[TestClass]
	public class LostVariableTests
	{
		[TestMethod]
		//       step, method, value of item, refused
		[DataRow("if %goodName% is not true then\n    throw error", "IsFalse", false, true)]
		[DataRow("if %app.desktopOpen% is true then\n call goal Reload", "IsTrue", false, true)]
		[DataRow("if %done% == false then call A", "IsFalse", "%done%", false)]
		// no variable is tested, only the body names one
		[DataRow("if 1 == 1 then write out %x%", "IsTrue", true, false)]
		public void Constant(string step, string function, object item, bool refused)
		{
			var gf = new GenericFunction("", function, [new Parameter("System.Boolean", "item", item)]);

			Assert.AreEqual(refused, Builder.LostVariable(step, gf) != null);
		}
	}
}
