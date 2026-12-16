using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PLang.Services.CompilerService;

namespace PLangTests.Services
{
	[TestClass]
	public class AssemblyGuardTests
	{
		private static byte[] Compile(string code)
		{
			var trusted = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
			var compilation = CSharpCompilation.Create("guard" + Guid.NewGuid().ToString("N"),
				new[] { CSharpSyntaxTree.ParseText(code) },
				trusted.Select(p => MetadataReference.CreateFromFile(p)),
				new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
			using var stream = new MemoryStream();
			var result = compilation.Emit(stream);
			Assert.IsTrue(result.Success, string.Join("\n", result.Diagnostics));
			return stream.ToArray();
		}

		private static IReadOnlyList<string> Check(string body) =>
			AssemblyGuard.Violations(Compile("using System; using System.IO; using System.Reflection; using System.Runtime.InteropServices; " +
				"public class C { " + body + " }"));

		[TestMethod]
		public void Allows_StreamsAndPathStrings()
		{
			Assert.AreEqual(0, Check("public string M(Stream s) { using var r = new StreamReader(s); return Path.Join(\"a\", r.ReadToEnd()); }").Count);
			Assert.AreEqual(0, Check("public int M() { return new MemoryStream().GetHashCode() + FileMode.Create.GetHashCode(); }").Count);
		}

		[TestMethod]
		public void Denies_FileDirectoryAndFileInfo()
		{
			CollectionAssert.AreEqual(new[] { "System.IO.File" }, Check("public string M() => File.ReadAllText(\"a\");").ToList());
			CollectionAssert.AreEqual(new[] { "System.IO.Directory" }, Check("public bool M() => Directory.Exists(\"a\");").ToList());
			CollectionAssert.AreEqual(new[] { "System.IO.FileInfo" }, Check("public long M() => new FileInfo(\"a\").Length;").ToList());
		}

		[TestMethod]
		public void Denies_ReadersThatOpenAPath_NotThoseThatTakeAStream()
		{
			CollectionAssert.AreEqual(new[] { "System.IO.StreamReader(string path)" }, Check("public object M() => new StreamReader(\"a\");").ToList());
			CollectionAssert.AreEqual(new[] { "System.IO.StreamWriter(string path)" }, Check("public object M() => new StreamWriter(\"a\");").ToList());
		}

		[TestMethod]
		public void Denies_ProcessSocketsLoadingAndNativeCalls()
		{
			CollectionAssert.AreEqual(new[] { "System.Diagnostics.Process" }, Check("public void M() { System.Diagnostics.Process.Start(\"a\"); }").ToList());
			CollectionAssert.AreEqual(new[] { "System.Net.Sockets.TcpClient" }, Check("public object M() => new System.Net.Sockets.TcpClient();").ToList());
			CollectionAssert.AreEqual(new[] { "System.Reflection.Assembly.LoadFrom" }, Check("public object M() => Assembly.LoadFrom(\"a.dll\");").ToList());
			CollectionAssert.Contains(Check("[DllImport(\"libc\")] static extern int getpid(); public int M() => getpid();").ToList(), "DllImport");
		}
	}
}
