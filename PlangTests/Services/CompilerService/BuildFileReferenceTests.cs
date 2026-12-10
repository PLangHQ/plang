using Microsoft.VisualStudio.TestTools.UnitTesting;
using PLang.Building.Model;
using PLang.Modules.CodeModule;
using PLang.Services.CompilerService;
using PLangTests;
using System.Reflection;

namespace PLang.Services.CompilerService.Tests
{
	[TestClass]
	public class BuildFileReferenceTests : BasePLangTest
	{
		[TestInitialize]
		public void Init()
		{
			base.Initialize();
		}

		private async Task Compiles(string source, string name)
		{
			var file = Path.Join(fileSystem.RootDirectory, name + ".cs");
			fileSystem.Directory.CreateDirectory(fileSystem.RootDirectory);
			var compiler = new CSharpCompiler(fileSystem, prParser, logger);
			var code = new PLang.Modules.CodeModule.Builder.FileCodeImplementationResponse("", name, file, "", source, "App", "C", "M", [], []);

			var build = typeof(CSharpCompiler).GetMethod("BuildFile", BindingFlags.NonPublic | BindingFlags.Instance)!;
			var error = await (Task<PLang.Errors.Builder.IBuilderError?>)build.Invoke(compiler, [code, new GoalStep(), memoryStack])!;

			Assert.IsNull(error, error?.Message);
		}

		[TestMethod]
		public async Task AFile_MayUseALibraryOfPlang_ThatIsNotLoaded()
		{
			await Compiles("namespace App; public class C { public string M() { return new MimeKit.MailboxAddress(\"a\", \"a@b.is\").Address; } }", "Mail");
		}

		[TestMethod]
		public async Task AnOrdinaryFile_StillCompiles()
		{
			await Compiles("using System.Linq; namespace App; public class C { public int M() { return new[] { 1, 2 }.Sum(); } }", "Plain");
		}
	}
}
