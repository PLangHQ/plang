using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PLang.Building.Model;
using PLangTests;
using System.Reflection;
using static PLang.Modules.BaseBuilder;

namespace PLang.Modules.ListDictionaryModule.Tests
{
	[TestClass]
	public class ChangeVariableTests : BasePLangTest
	{
		[TestInitialize]
		public void Init()
		{
			base.Initialize();
			container.RegisterInstance(appContext);
		}

		// The program as a step leaves it: the function names the variable, the method is handed a converted copy.
		private Program ProgramFor(string parameterName, string variable)
		{
			var program = new Program();
			var gf = new GenericFunction("", "", [new Parameter("System.Object", parameterName, variable)], null);
			typeof(BaseProgram).GetField("function", Flags)!.SetValue(program, gf);
			typeof(BaseProgram).GetField("memoryStack", Flags)!.SetValue(program, memoryStack);
			return program;
		}

		private const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

		private string Json(string name) => JToken.FromObject(memoryStack.Get(name)!).ToString(Newtonsoft.Json.Formatting.None);

		[TestMethod]
		public async Task DeleteFromList_ChangesAListReadFromJson()
		{
			memoryStack.Put("names", JArray.Parse("['a','b','c']"));

			Assert.IsTrue(await ProgramFor("listInstance", "%names%").DeleteFromList("b", ["a", "b", "c"]));

			Assert.AreEqual("[\"a\",\"c\"]", Json("names"));
		}

		[TestMethod]
		public async Task DeleteFromList_TakesOutAnObjectOfTheList()
		{
			memoryStack.Put("rows", JArray.Parse("[{'id':1},{'id':2}]"));

			Assert.IsTrue(await ProgramFor("listInstance", "%rows%").DeleteFromList(JObject.Parse("{'id':1}"), []));

			Assert.AreEqual("[{\"id\":2}]", Json("rows"));
		}

		[TestMethod]
		public async Task DeleteFromList_ChangesAPlainList()
		{
			memoryStack.Put("names", new List<object> { "a", "b" });

			Assert.IsTrue(await ProgramFor("listInstance", "%names%").DeleteFromList("a", ["a", "b"]));

			Assert.AreEqual("[\"b\"]", Json("names"));
		}

		[TestMethod]
		public async Task ClearList_EmptiesAListReadFromJson()
		{
			memoryStack.Put("names", JArray.Parse("['a','b']"));

			await ProgramFor("listInstance", "%names%").ClearList(["a", "b"]);

			Assert.AreEqual("[]", Json("names"));
		}

		[TestMethod]
		public async Task DeleteKeyFromDictionary_ChangesAnObjectReadFromJson()
		{
			memoryStack.Put("map", JObject.Parse("{'x':1,'y':2}"));

			Assert.IsTrue(await ProgramFor("dictionary", "%map%").DeleteKeyFromDictionary("x", new() { ["x"] = 1, ["y"] = 2 }));

			Assert.AreEqual("{\"y\":2}", Json("map"));
		}
	}
}
