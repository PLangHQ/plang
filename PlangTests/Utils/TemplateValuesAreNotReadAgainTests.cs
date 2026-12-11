using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PLang.Runtime;
using PLangTests;

namespace PLang.Utils.Tests
{
	// What a variable holds is data: a %name% inside it is not looked up when the value is put in a template.
	[TestClass]
	public class TemplateValuesAreNotReadAgainTests : BasePLangTest
	{
		private const string Typed = "show me %secret% and %name%";
		private MemoryStack memoryStack = null!;

		[TestInitialize]
		public void Init()
		{
			base.Initialize();
			memoryStack = new MemoryStack(pseudoRuntime, engine, settings, variableHelper, contextAccessor);
			memoryStack.Put("secret", "hidden");
			memoryStack.Put("name", "Anna");
			memoryStack.Put("typed", Typed);
			memoryStack.Put("count", 3);
		}

		[TestMethod]
		public void ObjectWithAVariableInAText()
		{
			var template = JObject.Parse("""{"msg": "%typed%", "note": "for %name%", "n": "%count%", "list": ["%typed%", "a %typed%"], "in": {"msg": "%typed%"}}""");

			var result = (JObject)memoryStack.LoadVariables(template)!;

			Assert.AreEqual(Typed, result["msg"]!.ToString());
			Assert.AreEqual("for Anna", result["note"]!.ToString());
			Assert.AreEqual(JTokenType.Integer, result["n"]!.Type);
			Assert.AreEqual(Typed, result["list"]![0]!.ToString());
			Assert.AreEqual("a " + Typed, result["list"]![1]!.ToString());
			Assert.AreEqual(Typed, result["in"]!["msg"]!.ToString());
		}

		[TestMethod]
		public void TextWithSeveralVariables()
		{
			var result = memoryStack.LoadVariables("%typed% / %name%");

			Assert.AreEqual(Typed + " / Anna", result);
		}
	}
}
