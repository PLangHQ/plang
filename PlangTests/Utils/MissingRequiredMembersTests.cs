using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using System.Reflection;
using static PLang.Modules.CodeModule.Builder;

namespace PLang.Utils.Tests
{
	[TestClass]
	public class MissingRequiredMembersTests
	{
		private static List<string> MissingRequiredMembers(JObject value, Type type)
		{
			var method = typeof(MethodHelper).GetMethod("MissingRequiredMembers", BindingFlags.NonPublic | BindingFlags.Static)!;
			return (List<string>)method.Invoke(null, [value, type, 0])!;
		}

		private static JObject BuiltImplementation() => JObject.Parse("""
			{
			  "Reasoning": "r", "Name": "Ipv6", "FileName": "Ipv6.cs", "Hash": "abc", "SourceCode": "class Ipv6 {}",
			  "Namespace": "App", "ClassName": "Ipv6", "MethodName": "Expand", "Parameters": [], "ReturnValues": []
			}
			""");

		[TestMethod]
		public void BuiltFileCodeImplementation_HasNothingMissing()
		{
			Assert.AreEqual(0, MissingRequiredMembers(BuiltImplementation(), typeof(FileCodeImplementationResponse)).Count);
		}

		[TestMethod]
		public void FileCodeImplementation_WithoutFileName_IsMissingIt()
		{
			var value = BuiltImplementation();
			value.Remove("FileName");

			CollectionAssert.AreEqual(new[] { "FileName" }, MissingRequiredMembers(value, typeof(FileCodeImplementationResponse)));
		}
	}
}
