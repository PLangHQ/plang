using Microsoft.VisualStudio.TestTools.UnitTesting;
using PLang.Runtime;

namespace PLangTests.Runtime
{
	[TestClass]
	public class CallerVariableTests
	{
		[DataTestMethod]
		[DataRow("Settings.ApiUrl")]
		[DataRow("settings.ApiUrl")]
		[DataRow("%Settings.ApiUrl%")]
		[DataRow(" Settings[ApiUrl]")]
		[DataRow("!app.user")]
		[DataRow("%!MemoryStack%")]
		[DataRow("!env.PATH")]
		public void ACallerDoesNotSetIt(string name) => Assert.IsFalse(GoalCalls.IsCallerVariable(name), name);

		[DataTestMethod]
		[DataRow("seq")]
		[DataRow("settingsName")]
		[DataRow("user.name")]
		[DataRow("%text%")]
		public void ACallerSetsIt(string name) => Assert.IsTrue(GoalCalls.IsCallerVariable(name), name);
	}
}
