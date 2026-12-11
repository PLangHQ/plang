using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using PLang.Interfaces;
using PLang.Modules.CryptographicModule;
using PLang.Services.EncryptionService;

namespace PLangTests.Modules.CryptographicModule
{
	// The key and the output of an hmac are written as text, hex or base64.
	[TestClass]
	public class HmacTests : BasePLangTest
	{
		private Program program = null!;

		[TestInitialize]
		public void Init()
		{
			base.Initialize();
			program = new Program(settings, Substitute.For<IEncryptionFactory>(), Substitute.For<PLang.Services.LlmService.ILlmServiceFactory>(), fileSystem);
		}

		[TestMethod]
		public async Task TextKeyHexOutputIsTheDefault()
		{
			var (mac, error) = await program.HashHmacShaInput("The quick brown fox jumps over the lazy dog", "key");

			Assert.IsNull(error);
			Assert.AreEqual("f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8", mac);
		}

		[TestMethod]
		public async Task HexKeyBase64Output()
		{
			// the same key as bytes: "key" is 6b6579
			var (mac, error) = await program.HashHmacShaInput("The quick brown fox jumps over the lazy dog", "6b6579", 256, "hex", "base64");

			Assert.IsNull(error);
			Assert.AreEqual(Convert.ToBase64String(Convert.FromHexString("f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8")), mac);
		}

		[TestMethod]
		public async Task OddHexKeyGetsAZeroAtTheEnd()
		{
			var (odd, _) = await program.HashHmacShaInput("x", "abc", 256, "hex");
			var (even, _) = await program.HashHmacShaInput("x", "abc0", 256, "hex");

			Assert.AreEqual(even, odd);
		}

		[TestMethod]
		public async Task Base64Key()
		{
			var (mac, error) = await program.HashHmacShaInput("The quick brown fox jumps over the lazy dog", Convert.ToBase64String("key"u8.ToArray()), 256, "base64");

			Assert.IsNull(error);
			Assert.AreEqual("f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8", mac);
		}

		[TestMethod]
		public async Task AnUnknownEncodingIsAnError()
		{
			var (_, keyError) = await program.HashHmacShaInput("x", "k", 256, "rot13");
			var (_, outputError) = await program.HashHmacShaInput("x", "k", 256, "text", "octal");
			var (_, hexError) = await program.HashHmacShaInput("x", "zz", 256, "hex");

			Assert.IsNotNull(keyError);
			Assert.IsNotNull(outputError);
			Assert.IsNotNull(hexError);
		}
	}
}
