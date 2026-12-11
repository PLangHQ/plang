using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using PLang.Building.Model;
using PLang.Interfaces;
using PLang.Modules.CryptographicModule;
using static PLang.Modules.BaseBuilder;

namespace PLangTests.Modules.CryptographicModule
{
	// Text written in quotes in a step is what is between the quotes.
	[TestClass]
	public class QuotedTextTests
	{
		private static async Task<bool> Refused(string stepText, string value)
		{
			var builder = new Builder(Substitute.For<ISettings>());
			var gf = new GenericFunction("", "Hash", [new Parameter("System.Object", "variable", value)], null);

			var (_, error) = await builder.BuilderValidate(new GoalStep { Text = stepText }, new Instruction(), gf);
			return error != null;
		}

		[TestMethod]
		public async Task QuotesInTheValueAreRefused()
		{
			Assert.IsTrue(await Refused("hash \"abc\" with sha256, no salt, write to %h%", "\"abc\""));
		}

		[TestMethod]
		public async Task TextWithoutQuotesIsAccepted()
		{
			Assert.IsFalse(await Refused("hash \"abc\" with sha256, no salt, write to %h%", "abc"));
		}

		[TestMethod]
		public async Task AVariableIsAccepted()
		{
			Assert.IsFalse(await Refused("hash %x% with sha256, no salt, write to %h%", "%x%"));
		}
	}
}
