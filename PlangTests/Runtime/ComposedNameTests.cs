using Microsoft.VisualStudio.TestTools.UnitTesting;
using PLang;
using PLang.Runtime;
using PLangTests;

namespace PLang.Runtime.Tests
{
	[TestClass]
	public class ComposedNameTests : BasePLangTest
	{
		[TestInitialize]
		public void Init()
		{
			base.Initialize();
			memoryStack.Put("%name%", "writer");
			memoryStack.Put("%bad%", "a.b");
		}

		[TestMethod]
		public void AName_IsComposed_AsItIsWritten()
		{
			Assert.AreEqual("%!app.writer%", memoryStack.ComposeName("%!app.%name%%"));
			Assert.AreEqual("!app.writer", memoryStack.ComposeName("!app.%name%"));
			Assert.AreEqual("%Settings.writer%", memoryStack.ComposeName("%Settings.%name%%"));
			Assert.AreEqual("%Settings.Tokenwriter%", memoryStack.ComposeName("%Settings.Token%name%%"));
		}

		[TestMethod]
		public void Text_WithComposedNames_KeepsTheRest()
		{
			Assert.AreEqual("a %!app.writer.output% b %name%", memoryStack.ComposeNames("a %!app.%name%.output% b %name%"));
			Assert.AreEqual("%Settings.User%:%Settings.Pass%", memoryStack.ComposeNames("%Settings.User%:%Settings.Pass%"));
		}

		[TestMethod]
		public void OtherNames_AreLeftAlone()
		{
			Assert.AreEqual("%list%", memoryStack.ComposeName("%list%"));
			Assert.AreEqual("%item_%name%%", memoryStack.ComposeName("%item_%name%%"));
		}

		[TestMethod]
		public void AValue_ThatIsNoNamePart_IsRefused()
		{
			Assert.ThrowsException<ArgumentException>(() => memoryStack.ComposeName("%!app.%bad%%"));
			Assert.ThrowsException<ArgumentException>(() => memoryStack.ComposeName("%Settings.%bad%%"));
		}
	}
}
