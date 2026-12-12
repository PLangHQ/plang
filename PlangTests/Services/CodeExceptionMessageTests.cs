using Microsoft.VisualStudio.TestTools.UnitTesting;
using PLang.Building.Model;
using PLang.Services.CompilerService;
using System.Reflection;

namespace PLangTests.Services
{
	[TestClass]
	public class CodeExceptionMessageTests
	{
		[TestMethod]
		public async Task TheMessageIsWhatTheCodeThrew()
		{
			var thrown = new TargetInvocationException(new KeyNotFoundException("no date here"));

			var error = await CodeExceptionHandler.GetError(null!, thrown, new CodeImplementationResponse("", "PLang", "Parse", "return;"), new GoalStep { Text = "[code] parse it" }, null!);

			Assert.AreEqual("CodeException", error!.Key);
			StringAssert.StartsWith(error.Message, "KeyNotFoundException: no date here");
		}
	}
}
