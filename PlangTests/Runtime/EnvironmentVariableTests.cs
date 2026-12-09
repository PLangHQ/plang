using Microsoft.VisualStudio.TestTools.UnitTesting;
using PLang.Errors;
using PLang.Utils;
using PLangTests;

namespace PLang.Runtime.Tests
{
	[TestClass]
	public class EnvironmentVariableTests : BasePLangTest
	{
		private const string Plain = "PLANG_TEST_ENV_PLAIN";
		private const string Json = "PLANG_TEST_ENV_MACHINE";

		[TestInitialize]
		public void Init()
		{
			base.Initialize();
			Environment.SetEnvironmentVariable(Plain, "plain-secret-value");
			Environment.SetEnvironmentVariable(Json, "{\"name\":\"box-one\",\"sizes\":[10,20],\"inner\":{\"key\":\"deep-secret\"}}");
		}

		[TestCleanup]
		public void Cleanup()
		{
			Environment.SetEnvironmentVariable(Plain, null);
			Environment.SetEnvironmentVariable(Json, null);
		}

		[TestMethod]
		public void Get_PlainValue_IsTheString()
		{
			Assert.AreEqual("plain-secret-value", memoryStack.Get($"%!env.{Plain}%")?.ToString());
		}

		[TestMethod]
		public void Get_NameInOtherCase_IsFound()
		{
			Assert.AreEqual("plain-secret-value", memoryStack.Get($"%!env.{Plain.ToLower()}%")?.ToString());
		}

		[TestMethod]
		public void Get_Unset_IsEmpty()
		{
			Assert.IsNull(memoryStack.Get("%!env.PLANG_TEST_ENV_NOT_SET%"));
		}

		[TestMethod]
		public void Get_JsonValue_MembersAreReachable()
		{
			Assert.AreEqual("box-one", memoryStack.Get($"%!env.{Json}.name%")?.ToString());
			Assert.AreEqual("box-one", memoryStack.Get($"%!env.{Json.ToLower()}.NAME%")?.ToString());
			Assert.AreEqual("20", memoryStack.Get($"%!env.{Json}.sizes[1]%")?.ToString());
			Assert.AreEqual("deep-secret", memoryStack.Get($"%!env.{Json}.inner.key%")?.ToString());
		}

		[TestMethod]
		public void LoadVariables_InsideText_IsReplaced()
		{
			Assert.AreEqual("a box-one b plain-secret-value c  d",
				memoryStack.LoadVariables($"a %!env.{Json}.name% b %!env.{Plain}% c %!env.PLANG_TEST_ENV_NOT_SET% d")?.ToString());
		}

		[TestMethod]
		public void Put_IsAnError()
		{
			Assert.ThrowsException<ExceptionWrapper>(() => memoryStack.Put($"%!env.{Plain}%", "changed"));
			Assert.AreEqual("plain-secret-value", memoryStack.Get($"%!env.{Plain}%")?.ToString());
		}

		[TestMethod]
		public void Get_Value_IsHiddenFromErrorsAndLogs()
		{
			memoryStack.Get($"%!env.{Json}.name%");
			memoryStack.Get($"%!env.{Plain}%");

			var shown = SensitiveValues.Redact("a plain-secret-value, deep-secret and box-one");
			Assert.IsFalse(shown!.Contains("plain-secret-value"));
			Assert.IsFalse(shown.Contains("deep-secret"));
			Assert.IsFalse(shown.Contains("box-one"));
		}
	}
}
