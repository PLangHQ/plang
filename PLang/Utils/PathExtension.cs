using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PLang.Utils
{
	public static class PathExtension
	{
		public static string AdjustPathToOs(this string path)
		{
			if (string.IsNullOrEmpty(path)) return path;
			
			if (Path.DirectorySeparatorChar == '\\')
			{
				path = path.Replace('/', Path.DirectorySeparatorChar);
				if (path.StartsWith("\\\\"))
				{
					path = "\\\\" + path.Substring(2).Replace("\\\\", "\\");
				}
				else
				{
					path = path.Replace("\\\\", "\\");
				}
				return path;
			}
			else
			{
				path = path.Replace('\\', Path.DirectorySeparatorChar);
				if (path.StartsWith("//"))
				{
					path = "//" + path.Substring(2).Replace("//", "/");
				}
				else
				{
					path = path.Replace("//", "/");
				}
				return path;
			}

		}

		/// <summary>
		/// The part of the path below the root, starting with a separator ("/app/a/b" with the root "/app" is "/a/b").
		/// When the root is the root of the disk ("/") the whole path is that part and is returned as it is.
		/// </summary>
		public static string WithoutRoot(this string path, string root)
		{
			var folder = root.TrimEnd(Path.DirectorySeparatorChar);
			return folder.Length == 0 ? path : path.Replace(folder, "");
		}

		public static string RemoveExtension(this string path)
		{
			if (!path.Contains(".")) return path;
			return path.Substring(0, path.LastIndexOf("."));
		}
	}
}
