using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PLang.Modules.CodeModule;

namespace PLangTests.Modules.CodeModule
{
	[TestClass]
	public class CompiledAssembliesTests
	{
		private static void Compile(string path, string word)
		{
			var tree = CSharpSyntaxTree.ParseText($"public class Say {{ public static string Word() => \"{word}\"; }}");
			var compilation = CSharpCompilation.Create("Say", new[] { tree },
				new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location), MetadataReference.CreateFromFile(System.Reflection.Assembly.Load("System.Runtime").Location) },
				new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
			if (File.Exists(path)) File.Delete(path);
			using var stream = File.Create(path);
			Assert.IsTrue(compilation.Emit(stream).Success);
		}

		[TestMethod]
		public void ReplacedDll_IsLoadedAgainAtTheNextLoad()
		{
			var folder = Path.Combine(Path.GetTempPath(), "compiled-" + Guid.NewGuid());
			Directory.CreateDirectory(folder);
			try
			{
				var path = Path.Combine(folder, "Say.dll");
				Compile(path, "first");
				var first = CompiledAssemblies.Load(path);
				Assert.AreEqual("first", first.GetType("Say")!.GetMethod("Word")!.Invoke(null, null));
				Assert.AreSame(first, CompiledAssemblies.Load(path));

				Compile(path, "second, and longer");
				File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
				var second = CompiledAssemblies.Load(path);
				Assert.AreEqual("second, and longer", second.GetType("Say")!.GetMethod("Word")!.Invoke(null, null));
			}
			finally
			{
				Directory.Delete(folder, true);
			}
		}
	}
}
