using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PLang.Modules.MathModule.Tests
{
	// Whole numbers past 32 bit are computed, not wrapped round to a negative number.
	[TestClass]
	public class OverflowTests
	{
		[TestMethod]
		[DataRow("2000000000 + 480000000", 2480000000L)]
		[DataRow("620 * 10000000", 6200000000L)]
		[DataRow("2000000000 - -2000000000", 4000000000L)]
		[DataRow("Abs(-5) + 2000000000 + 2000000000", 4000000005L)]
		public void Large(string text, long expected)
		{
			var result = Program.CreateExpression(text).Evaluate();

			Assert.AreEqual((double)expected, Convert.ToDouble(result));
		}

		[TestMethod]
		[DataRow("9223372036854775807 + 1")]
		[DataRow("100000 * 100000 * 100000 * 100000")]
		public void TooLargeFails(string text)
		{
			Assert.ThrowsException<OverflowException>(() => Program.CreateExpression(text).Evaluate());
		}

		[TestMethod]
		public void SmallStaysInt()
		{
			Assert.AreEqual(3, Program.Narrow(Program.CreateExpression("1 + 2").Evaluate()));
			Assert.AreEqual(3.5, Program.Narrow(Program.CreateExpression("7 / 2").Evaluate()));
			Assert.AreEqual(2480000000L, Program.Narrow(Program.CreateExpression("2000000000 + 480000000").Evaluate()));
		}
	}
}
