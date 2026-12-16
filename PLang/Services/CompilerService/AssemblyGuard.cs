using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace PLang.Services.CompilerService
{
	/// <summary>
	/// Reads the types and calls a compiled assembly refers to and names the ones that reach the machine without going through
	/// plang: files and folders (code uses IPLangFileSystem), processes, sockets, native calls and loading other assemblies.
	/// It reads the assembly itself, so it holds for code compiled by the builder and for a .dll that was put there by hand.
	/// </summary>
	public static class AssemblyGuard
	{
		private static readonly HashSet<string> DeniedTypes = new(StringComparer.Ordinal)
		{
			"System.IO.File",
			"System.IO.FileInfo",
			"System.IO.Directory",
			"System.IO.DirectoryInfo",
			"System.IO.FileSystemInfo",
			"System.IO.FileStream",
			"System.IO.FileSystemWatcher",
			"System.IO.DriveInfo",
			"System.IO.RandomAccess",
			"System.IO.UnixFileMode",
			"Microsoft.Win32.SafeHandles.SafeFileHandle",
			"System.Diagnostics.Process",
			"System.Diagnostics.ProcessStartInfo",
			"System.Runtime.Loader.AssemblyLoadContext",
			"System.Runtime.InteropServices.NativeLibrary",
			"System.Runtime.InteropServices.DllImportAttribute",
		};

		private static readonly string[] DeniedNamespaces = { "System.Net.Sockets" };

		/// <summary>Types whose constructor that takes a path as its first argument opens the file on the machine.</summary>
		private static readonly HashSet<string> DeniedPathConstructors = new(StringComparer.Ordinal)
		{
			"System.IO.StreamReader",
			"System.IO.StreamWriter",
			"System.IO.BinaryReader",
			"System.IO.BinaryWriter"
		};

		private static readonly HashSet<string> DeniedAssemblyMethods = new(StringComparer.Ordinal)
		{
			"Load", "LoadFrom", "LoadFile", "LoadWithPartialName", "UnsafeLoadFrom"
		};

		/// <summary>The names of the denied types and calls the assembly uses. Empty when it uses none.</summary>
		public static IReadOnlyList<string> Violations(byte[] assembly)
		{
			var found = new SortedSet<string>(StringComparer.Ordinal);

			using var peReader = new PEReader(new MemoryStream(assembly, writable: false));
			if (!peReader.HasMetadata) return found.ToList();
			var reader = peReader.GetMetadataReader();

			foreach (var handle in reader.TypeReferences)
			{
				var typeRef = reader.GetTypeReference(handle);
				var ns = reader.GetString(typeRef.Namespace);
				var name = ns + "." + reader.GetString(typeRef.Name);

				if (DeniedTypes.Contains(name) || DeniedNamespaces.Any(d => ns == d || ns.StartsWith(d + ".", StringComparison.Ordinal)))
				{
					found.Add(name);
				}
			}

			foreach (var handle in reader.MemberReferences)
			{
				var member = reader.GetMemberReference(handle);
				if (member.Parent.Kind != HandleKind.TypeReference) continue;

				var typeRef = reader.GetTypeReference((TypeReferenceHandle)member.Parent);
				var typeName = reader.GetString(typeRef.Namespace) + "." + reader.GetString(typeRef.Name);
				var memberName = reader.GetString(member.Name);

				if (memberName == ".ctor" && DeniedPathConstructors.Contains(typeName) && FirstArgumentIsString(reader, member))
				{
					found.Add(typeName + "(string path)");
				}
				else if (typeName == "System.Reflection.Assembly" && DeniedAssemblyMethods.Contains(memberName))
				{
					found.Add(typeName + "." + memberName);
				}
			}

			// A method declared with a native import (DllImport) calls code outside plang.
			foreach (var handle in reader.MethodDefinitions)
			{
				if (reader.GetMethodDefinition(handle).GetImport().Module.IsNil == false)
				{
					found.Add("DllImport");
				}
			}

			return found.ToList();
		}

		/// <summary>The message the builder gives the LLM and the user when code uses denied types.</summary>
		public static string Message(IReadOnlyList<string> violations)
		{
			return "The code uses " + string.Join(", ", violations) + ", which reach the machine without going through plang. " +
				"Files and folders must be used through the injected IPLangFileSystem (fileSystem.File, fileSystem.Directory, " +
				"fileSystem.Path, fileSystem.FileStream). Processes, sockets, native calls and loading assemblies are not allowed in code.";
		}

		private static bool FirstArgumentIsString(MetadataReader reader, MemberReference member)
		{
			// A method signature is: calling convention, parameter count, return type, then the parameters.
			// A constructor returns void (0x01) and a string parameter is 0x0E.
			var blob = reader.GetBlobBytes(member.Signature);
			return blob.Length > 3 && blob[1] >= 1 && blob[2] == 0x01 && blob[3] == 0x0E;
		}
	}
}
