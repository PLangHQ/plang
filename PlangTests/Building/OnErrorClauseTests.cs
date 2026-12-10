using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Reflection;

namespace PLang.Building.Tests
{
	[TestClass]
	public class OnErrorClauseTests
	{
		private static int Count(string text)
		{
			var method = typeof(StepBuilder).GetMethod("CountOnErrorClauses", BindingFlags.NonPublic | BindingFlags.Static)!;
			return (int)method.Invoke(null, [text])!;
		}

		[TestMethod]
		public void AClause_OnTheNextLine_Counts()
		{
			Assert.AreEqual(1, Count("throw error \"inner\", key: \"Inner\"\n    on error call Recover"));
		}

		[TestMethod]
		public void WordsInQuotes_AndOnErrorLine_DoNotCount()
		{
			Assert.AreEqual(0, Count("throw error \"on error call X\""));
			Assert.AreEqual(0, Count("start terminal x, on error line call Log"));
		}
	}
}
