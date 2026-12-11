using PLang.Interfaces;
using PLang.Utils;
using SkiaSharp;
using System.Net;
using System.Text;

namespace PLang.Modules.WebViewModule.Renderers.Chromium
{
	// Hands the screen's page and the files beside it to the browser, on the loopback address. It also answers with the
	// manifest that makes the page an Isolated Web App, which is what lets it hold <controlledframe> elements. It serves
	// files only and has no way to run anything; names starting with a dot (.db, .build) are not served.
	internal sealed class ScreenServer : IDisposable
	{
		private const string ManifestPath = "/.well-known/manifest.webmanifest";
		private const string IconPrefix = "/plang-screen-icon-";
		private static readonly int[] IconSizes = [144, 512];

		private const string Manifest = """
			{"name":"plang","version":"1.0.0","start_url":"/","scope":"/","display":"standalone",
			 "icons":[{"src":"/plang-screen-icon-144.png","sizes":"144x144","type":"image/png"},{"src":"/plang-screen-icon-512.png","sizes":"512x512","type":"image/png"}],
			 "permissions_policy":{"cross-origin-isolated":["self"],"controlled-frame":["self"],"camera":["self"],"microphone":["self"],"geolocation":["self"],"clipboard-read":["self"],"clipboard-write":["self"],"fullscreen":["self"],"autoplay":["self"]}}
			""";

		private readonly IPLangFileSystem fileSystem;
		private readonly string folder;
		private readonly string page;
		private readonly HttpListener listener;

		public ScreenServer(IPLangFileSystem fileSystem, string pageFile, int port)
		{
			this.fileSystem = fileSystem;
			page = pageFile;
			folder = Path.GetDirectoryName(pageFile)!;
			listener = new HttpListener();
			listener.Prefixes.Add($"http://127.0.0.1:{port}/");
			try
			{
				listener.Start();
			}
			catch (HttpListenerException ex)
			{
				throw new RendererException($"The screen cannot use port {port}, another program has it, perhaps this app running twice. {ex.Message}");
			}
			_ = Task.Run(Serve);
		}

		private async Task Serve()
		{
			while (listener.IsListening)
			{
				HttpListenerContext request;
				try
				{
					request = await listener.GetContextAsync();
				}
				catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
				{
					return;
				}
				_ = Task.Run(() => Answer(request));
			}
		}

		private async Task Answer(HttpListenerContext context)
		{
			var response = context.Response;
			try
			{
				var (content, type) = await Find(Uri.UnescapeDataString(context.Request.Url!.AbsolutePath));
				if (content == null)
				{
					response.StatusCode = 404;
					return;
				}
				response.ContentType = type;
				response.Headers["Cache-Control"] = "no-cache";
				response.ContentLength64 = content.Length;
				await response.OutputStream.WriteAsync(content);
			}
			catch (Exception ex) when (ex is IOException or HttpListenerException or UnauthorizedAccessException)
			{
				response.StatusCode = 500;
			}
			finally
			{
				response.Close();
			}
		}

		private async Task<(byte[]? Content, string Type)> Find(string path)
		{
			if (path == ManifestPath) return (Encoding.UTF8.GetBytes(Manifest), "application/manifest+json");

			foreach (var size in IconSizes)
			{
				if (path == $"{IconPrefix}{size}.png") return (Icon(size), "image/png");
			}

			string file = page;
			if (path != "/")
			{
				var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
				if (parts.Any(p => p.StartsWith('.') || p.Contains('\\'))) return (null, "");
				file = Path.GetFullPath(Path.Join(folder, string.Join(Path.DirectorySeparatorChar, parts)));
				if (!file.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal)) return (null, "");
			}
			if (!fileSystem.File.Exists(file)) return (null, "");

			var type = MimeTypeHelper.GetWebMimeType(file) ?? "application/octet-stream";
			if (type.StartsWith("text/", StringComparison.Ordinal)) type += "; charset=utf-8";
			return (await fileSystem.File.ReadAllBytesAsync(file), type);
		}

		private static byte[] Icon(int size)
		{
			using var bitmap = new SKBitmap(size, size);
			bitmap.Erase(new SKColor(0x1f, 0x9d, 0x6b));
			using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
			return data.ToArray();
		}

		public void Dispose()
		{
			listener.Close();
		}
	}
}
