using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using PLang.Building;
using PLang.SafeFileSystem;

namespace PLangTests.Building
{
	[TestClass]
	public class AppFileTests
	{
		private string appPath = null!;

		[TestInitialize]
		public void Setup()
		{
			appPath = System.IO.Path.Join(System.IO.Path.GetTempPath(), "appfile-" + Guid.NewGuid());
			Directory.CreateDirectory(System.IO.Path.Join(appPath, ".build"));
		}

		[TestCleanup]
		public void Cleanup()
		{
			if (Directory.Exists(appPath)) Directory.Delete(appPath, true);
		}

		[TestMethod]
		public void EnsureId_MakesAGuidAndKeepsIt()
		{
			var fileSystem = new PLangFileSystem(appPath, "/");

			var first = AppFile.EnsureId(fileSystem);
			var second = AppFile.EnsureId(fileSystem);

			Assert.IsTrue(Guid.TryParse(first, out _));
			Assert.AreEqual(first, second);
			var file = JObject.Parse(File.ReadAllText(System.IO.Path.Join(appPath, ".build", "app.pr")));
			Assert.AreEqual(first, (string?)file["id"]);
			Assert.AreEqual(1, file.Count);
		}

		[TestMethod]
		public void EnsureId_MakesTheFileAgainWhenItCannotBeRead()
		{
			File.WriteAllText(System.IO.Path.Join(appPath, ".build", "app.pr"), "not json");
			var fileSystem = new PLangFileSystem(appPath, "/");

			var id = AppFile.EnsureId(fileSystem);

			Assert.IsTrue(Guid.TryParse(id, out _));
			Assert.AreEqual(id, AppFile.EnsureId(fileSystem));
		}
	}
}
