using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PLang.Utils.Tests
{
	[TestClass]
	public class ExceptionHelperTests
	{
		[TestMethod]
		[DataRow(0)]
		[DataRow(1)]
		[DataRow(2)]
		public void GetLowestException_ReturnsTheInnermost(int depth)
		{
			var innermost = new InvalidOperationException("cause");
			Exception exception = innermost;
			for (int i = 0; i < depth; i++) exception = new Exception("wrapper", exception);

			Assert.AreSame(innermost, ExceptionHelper.GetLowestException(exception));
		}
	}
}
