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
		// The sizes the window manager, the taskbar and the title bar ask for; the browser takes the one that is closest to each use.
		private static readonly int[] IconSizes = [16, 24, 32, 48, 64, 96, 128, 144, 192, 256, 384, 512];

		/// <summary>Changes with the sizes above, so an app installed with other sizes is installed again.</summary>
		public static readonly string IconSetVersion = string.Join("-", IconSizes);

		private static readonly string IconList = string.Join(",", IconSizes.Select(size =>
			$"{{\"src\":\"/plang-screen-icon-{size}.png\",\"sizes\":\"{size}x{size}\",\"type\":\"image/png\",\"purpose\":\"any\"}}"));

		private const string ManifestTemplate = """
			{"name":__NAME__,"version":"1.0.0","start_url":"/","scope":"/","display":"standalone",
			 "icons":[__ICONS__],
			 "permissions_policy":{"cross-origin-isolated":["self"],"controlled-frame":["self"],"camera":["self"],"microphone":["self"],"geolocation":["self"],"clipboard-read":["self"],"clipboard-write":["self"],"fullscreen":["self"],"autoplay":["self"]}}
			""";

		private readonly IPLangFileSystem fileSystem;
		private readonly string folder;
		private readonly string page;
		private readonly string manifest;
		private readonly byte[]?[] icons;
		private readonly HttpListener listener;

		/// <param name="title">The app's name in the manifest, which is what its window is called until the page has a title.</param>
		/// <param name="iconFile">A png that is the window's icon; without it the icon is a plain green square.</param>
		public ScreenServer(IPLangFileSystem fileSystem, string pageFile, int port, string? title = null, string? iconFile = null)
		{
			this.fileSystem = fileSystem;
			manifest = ManifestTemplate.Replace("__ICONS__", IconList).Replace("__NAME__", Newtonsoft.Json.JsonConvert.SerializeObject(string.IsNullOrWhiteSpace(title) ? "plang" : title));
			icons = IconSizes.Select(size => iconFile == null ? Icon(size) : Icon(size, fileSystem.File.ReadAllBytes(iconFile))).ToArray();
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
			if (path == ManifestPath) return (Encoding.UTF8.GetBytes(manifest), "application/manifest+json");

			for (int i = 0; i < IconSizes.Length; i++)
			{
				if (path == $"{IconPrefix}{IconSizes[i]}.png") return (icons[i], "image/png");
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

		/// <summary>The picture, in a square of size by size, as png.</summary>
		private static byte[] Icon(int size, byte[] picture)
		{
			using var square = Square(picture, size);
			using var data = square.Encode(SKEncodedImageFormat.Png, 100);
			return data.ToArray();
		}

		/// <summary>The picture's pixels in a square of size by size, one 0xAARRGGBB each.</summary>
		public static uint[] Pixels(byte[] picture, int size)
		{
			using var square = Square(picture, size);
			var pixels = new uint[size * size];
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++) pixels[y * size + x] = (uint)square.GetPixel(x, y);
			}
			return pixels;
		}

		// A file that is not a picture is an error the app's author sees.
		private static SKBitmap Square(byte[] picture, int size)
		{
			using var source = SKBitmap.Decode(picture) ?? throw new RendererException("The icon is not a picture the screen can read; use a png file.");
			var square = new SKBitmap(size, size);
			using var canvas = new SKCanvas(square);
			canvas.Clear(SKColors.Transparent);
			// The whole picture, in proportion, in the middle.
			float scale = Math.Min((float)size / source.Width, (float)size / source.Height);
			float width = source.Width * scale, height = source.Height * scale;
			canvas.DrawBitmap(source, new SKRect((size - width) / 2, (size - height) / 2, (size + width) / 2, (size + height) / 2),
				new SKSamplingOptions(SKCubicResampler.CatmullRom), null);
			return square;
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
