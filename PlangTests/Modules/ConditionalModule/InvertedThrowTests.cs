using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using static PLang.Modules.BaseBuilder;

namespace PLang.Modules.ConditionalModule.Tests
{
	// A step that throws when its condition holds must not be built to throw when it does not.
	[TestClass]
	public class InvertedThrowTests
	{
		[TestMethod]
		//       step, method, error on the false side, refused
		[DataRow("if %total% != 85 then throw error \"FAIL\"", "IsNotEqual", false, false)]
		[DataRow("if %total% != 85 then throw error \"FAIL\"", "IsNotEqual", true, true)]
		// the same test turned around
		[DataRow("if %total% != 85 then throw error \"FAIL\"", "IsEqual", true, false)]
		[DataRow("if %total% != 85 then throw error \"FAIL\"", "IsEqual", false, true)]
		[DataRow("if %name% is empty then throw \"No name\", 404", "IsEmpty", false, false)]
		[DataRow("if %name% is empty then throw \"No name\", 404", "IsEmpty", true, true)]
		[DataRow("if %done% == true then end goal", "IsTrue", true, true)]
		[DataRow("if %done% is true then call A, else throw \"x\"", "IsTrue", true, false)]
		public void Side(string step, string function, bool onFalse, bool refused)
		{
			var error = new JObject { ["Message"] = "x" };
			var gf = new GenericFunction("", function, [new Parameter("PLang.Models.ErrorInfo", onFalse ? "throwErrorOnFalse" : "throwErrorOnTrue", error)]);

			Assert.AreEqual(refused, Builder.InvertedThrow(step, gf) != null);
		}
	}
}
