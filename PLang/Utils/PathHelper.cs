using PLang.Building.Model;
using PLang.Interfaces;
using PLang.SafeFileSystem;
using PLang.Services.OutputStream.Messages;
using Sprache;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace PLang.Utils
{
	public class PathHelper
	{
		static readonly char[] InvalidNameChars =
	(System.IO.Path.GetInvalidFileNameChars().Concat(new[] { ':', '*', '?', '"', '<', '>', '|' })).Distinct().ToArray();

		public static bool IsTemplateFile(string input)
		{
			if (string.IsNullOrWhiteSpace(input)) return false;
			if (input.IndexOfAny(new[] { '\n', '\r' }) >= 0) return false;
			input = input.Trim();
			if (Encoding.UTF8.GetByteCount(input) > 255) return false;

			var parts = input.Split(new[] { '/', '\\' }, StringSplitOptions.None);
			if (parts.Length == 0) return false;

			// filename (last segment) must exist and have a short extension
			var file = parts[^1];
			if (string.IsNullOrWhiteSpace(file)) return false;
			if (file.IndexOfAny(InvalidNameChars) >= 0) return false;

			var ext = System.IO.Path.GetExtension(file);
			if (string.IsNullOrEmpty(ext) || ext.Length < 2 || ext.Length > 10) return false; // includes the dot
			var nameNoExt = System.IO.Path.GetFileNameWithoutExtension(file);
			if (string.IsNullOrWhiteSpace(nameNoExt)) return false;
			if (file.EndsWith(" ") || file.EndsWith(".")) return false; // Win-safe

			// directories: valid names, and (by design) no whitespace to avoid matching sentences
			for (int i = 0; i < parts.Length - 1; i++)
			{
				var seg = parts[i];
				if (string.IsNullOrEmpty(seg)) continue; // allow leading "/" or "C:\"
				if (seg.IndexOfAny(InvalidNameChars) >= 0) return false;
				if (seg.Any(char.IsWhiteSpace)) return false; // tighten to avoid natural-language text
				if (seg.EndsWith(" ") || seg.EndsWith(".")) return false;
			}

			// reject if input contains obvious sentence punctuation outside path charset
			if (!Regex.IsMatch(input, @"^[\p{L}\p{N}\s._\-\\/]+$")) return false;

			return true;
		}
		public static string GetSystemPath(string? path, IPLangFileSystem fileSystem, Goal goal)
		{
			return fileSystem.Path.Join(fileSystem.SystemDirectory, goal.RelativeGoalFolderPath, path);
		}

		/// <summary>The error for a path that starts with /// where there are no network drives (Linux).</summary>
		public static Exception NetworkPathNotSupported(string path)
		{
			return new NotSupportedException($"The path '{path}' starts with ///, which is a network drive (\\\\server\\share) and exists on Windows only. " +
				"To reach a folder outside the app on Linux, write it with // (the root of the drive), e.g. //proc or //home/user/folder. A network share is mounted first, e.g. //mnt/share.");
		}

		/// <summary>True when the path is the folder or something under it.</summary>
		public static bool IsSameOrInside(string path, string folder)
		{
			var separator = System.IO.Path.DirectorySeparatorChar;
			return (path.TrimEnd(separator) + separator).StartsWith(folder.TrimEnd(separator) + separator, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// True when the path is in the system or os folder of the installation and the app is not. Those folders lie
		/// under the app folder when that is far up the tree ("/"), and are still plang's, not the app's.
		/// </summary>
		public static bool IsPlangInstallation(string path, IPLangFileSystem fileSystem)
		{
			return new[] { fileSystem.SystemDirectory, fileSystem.OsDirectory }
				.Where(installation => !string.IsNullOrEmpty(installation))
				.Any(installation => IsSameOrInside(path, installation) && !IsSameOrInside(fileSystem.RootDirectory, installation));
		}

		public static string GetPath(string? path, IPLangFileSystem fileSystem, Goal? goal)
		{
			if (string.IsNullOrEmpty(path))
			{
				path = fileSystem.GoalsPath;
			}
			var pathWithDirSep = path.AdjustPathToOs();

			string startOfPath = (pathWithDirSep.Length > 3) ? pathWithDirSep.Substring(0, 3) : pathWithDirSep;
			if (startOfPath == (fileSystem.Path.DirectorySeparatorChar.ToString() + fileSystem.Path.DirectorySeparatorChar.ToString() + fileSystem.Path.DirectorySeparatorChar.ToString()))
			{
				// "///server/share" is a network drive (\\server\share), it exists on Windows only.
				if (!OperatingSystem.IsWindows()) throw NetworkPathNotSupported(path);

				var absolutePath = pathWithDirSep.Substring(1);
				return fileSystem.Path.GetFullPath(absolutePath);
			}


			startOfPath = (pathWithDirSep.Length > 2) ? pathWithDirSep.Substring(0, 2) : pathWithDirSep;
			if (startOfPath == (fileSystem.Path.DirectorySeparatorChar.ToString() + fileSystem.Path.DirectorySeparatorChar.ToString()))
			{
				// "//file.txt" is the root of the drive: c:\file.txt on Windows, /file.txt on Linux. On Linux the root is
				// returned as "//file.txt", the form PLangFileSystem.ValidatePath takes as an OS path (a single "/" is the
				// app's root there).
				if (!OperatingSystem.IsWindows() && fileSystem.Path.DirectorySeparatorChar == '/')
				{
					var rootPath = fileSystem.Path.GetFullPath(pathWithDirSep.Substring(1));
					return fileSystem.Path.DirectorySeparatorChar + rootPath;
				}
				var absolutePath = JoinRootWithPath(fileSystem, fileSystem.Path.GetPathRoot(fileSystem.RootDirectory), pathWithDirSep);
				return fileSystem.Path.GetFullPath(absolutePath);
			}

			//allow c:\file.txt path
			if (Environment.OSVersion.Platform == PlatformID.Win32NT && fileSystem.Path.IsPathRooted(pathWithDirSep) && !pathWithDirSep.StartsWith(fileSystem.Path.DirectorySeparatorChar.ToString()))
			{
				return pathWithDirSep;
			}
			

			if (pathWithDirSep.StartsWith(fileSystem.Path.DirectorySeparatorChar.ToString()))
			{
				pathWithDirSep = JoinRootWithPath(fileSystem, fileSystem.RootDirectory, pathWithDirSep);
				return fileSystem.Path.GetFullPath(pathWithDirSep);
			}
			else
			{
				if (goal != null && goal.AbsoluteGoalFolderPath.StartsWith(fileSystem.RootDirectory) && !IsPlangInstallation(goal.AbsoluteGoalFolderPath, fileSystem))
				{
					pathWithDirSep = JoinRootWithPath(fileSystem, goal.AbsoluteGoalFolderPath, pathWithDirSep);
				}
				else
				{
					pathWithDirSep = JoinRootWithPath(fileSystem, fileSystem.RootDirectory, pathWithDirSep);
				}
				pathWithDirSep = fileSystem.Path.GetFullPath(pathWithDirSep);
			}
			return pathWithDirSep;
		}

		public static string JoinRootWithPath(IPLangFileSystem fileSystem, string rootPath, string path2)
		{
			if (path2.StartsWith(rootPath)) return path2;
			return fileSystem.Path.Join(rootPath, path2);
		}
	}

}
