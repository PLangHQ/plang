using System.Runtime.InteropServices;

namespace PLang.Modules.WebViewModule.Renderers.Chromium
{
	// Chromium gives its window one icon of 32 pixels. A taskbar that wants a bigger one (the Windows taskbar of WSLg) shows a
	// generic icon. The icon of the screen is set on the browser's windows as _NET_WM_ICON with several sizes, over the
	// X11 display the app has (X11, or XWayland under Wayland). Without a display, or a display that does not let the app in,
	// nothing is set and the icon is the browser's own.
	internal static class X11WindowIcon
	{
		public static readonly int[] Sizes = [16, 24, 32, 48, 64, 96, 128, 256, 512];

		private delegate int ErrorHandler(IntPtr display, IntPtr error);

		// Kept for as long as the process lives: X calls it, and the default handler ends the process.
		private static readonly ErrorHandler Ignore = (_, _) => 0;

		[DllImport("libX11.so.6")] private static extern IntPtr XOpenDisplay(string? name);
		[DllImport("libX11.so.6")] private static extern int XCloseDisplay(IntPtr display);
		[DllImport("libX11.so.6")] private static extern IntPtr XDefaultRootWindow(IntPtr display);
		[DllImport("libX11.so.6")] private static extern IntPtr XInternAtom(IntPtr display, string name, bool onlyIfExists);
		[DllImport("libX11.so.6")] private static extern int XQueryTree(IntPtr display, IntPtr window, out IntPtr root, out IntPtr parent, out IntPtr children, out uint count);
		[DllImport("libX11.so.6")] private static extern int XFree(IntPtr data);
		[DllImport("libX11.so.6")] private static extern int XGetWindowProperty(IntPtr display, IntPtr window, IntPtr property, IntPtr offset, IntPtr length, bool delete, IntPtr requestType,
			out IntPtr actualType, out int actualFormat, out IntPtr items, out IntPtr bytesAfter, out IntPtr data);
		[DllImport("libX11.so.6")] private static extern int XChangeProperty(IntPtr display, IntPtr window, IntPtr property, IntPtr type, int format, int mode, IntPtr data, int count);
		[DllImport("libX11.so.6")] private static extern int XFlush(IntPtr display);
		[DllImport("libX11.so.6")] private static extern IntPtr XSetErrorHandler(ErrorHandler handler);

		/// <summary>
		/// Sets the icon on the windows of the process: each picture is [width, height, pixels as 0xAARRGGBB]. Looks for the windows for
		/// up to a few seconds, since the browser has not made them yet when the screen is opened, and sets the icon again later,
		/// since the browser may set its own once its page has loaded.
		/// </summary>
		public static async Task Apply(int processId, IReadOnlyList<(int Size, uint[] Pixels)> pictures, CancellationToken cancel)
		{
			if (!OperatingSystem.IsLinux() || string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"))) return;

			try
			{
				var data = new List<long>();
				foreach (var (size, pixels) in pictures)
				{
					data.Add(size);
					data.Add(size);
					data.AddRange(pixels.Select(p => (long)p));
				}

				var applied = 0;
				for (int attempt = 0; attempt < 60 && applied < 3 && !cancel.IsCancellationRequested; attempt++)
				{
					await Task.Delay(attempt < 20 ? 250 : 1000, cancel);
					// A first set once the window is there, then after the browser has settled and again later.
					if (Set(processId, data) > 0) applied++;
					if (applied > 0) await Task.Delay(applied == 1 ? 2500 : 6000, cancel);
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
			{
				// No X11 library on this machine.
			}
		}

		// The number of windows that got the icon.
		private static int Set(int processId, List<long> data)
		{
			XSetErrorHandler(Ignore);
			var display = XOpenDisplay(null);
			if (display == IntPtr.Zero) return 0;

			var buffer = Marshal.AllocHGlobal(data.Count * IntPtr.Size);
			try
			{
				for (int i = 0; i < data.Count; i++) Marshal.WriteIntPtr(buffer, i * IntPtr.Size, (IntPtr)data[i]);

				var pid = XInternAtom(display, "_NET_WM_PID", false);
				var klass = XInternAtom(display, "WM_CLASS", false);
				var icon = XInternAtom(display, "_NET_WM_ICON", false);
				var cardinal = (IntPtr)6;

				int set = 0;
				foreach (var window in Windows(display, XDefaultRootWindow(display), 4))
				{
					if (Cardinal(display, window, pid) != processId) continue;
					if (!Has(display, window, klass)) continue;
					XChangeProperty(display, window, icon, cardinal, 32, 0, buffer, data.Count);
					set++;
				}
				XFlush(display);
				return set;
			}
			finally
			{
				Marshal.FreeHGlobal(buffer);
				XCloseDisplay(display);
			}
		}

		private static IEnumerable<IntPtr> Windows(IntPtr display, IntPtr window, int depth)
		{
			if (XQueryTree(display, window, out _, out _, out var children, out var count) == 0 || children == IntPtr.Zero) yield break;
			var found = new IntPtr[count];
			for (int i = 0; i < count; i++) found[i] = Marshal.ReadIntPtr(children, i * IntPtr.Size);
			XFree(children);

			foreach (var child in found)
			{
				yield return child;
				if (depth > 1)
				{
					foreach (var inner in Windows(display, child, depth - 1)) yield return inner;
				}
			}
		}

		private static long Cardinal(IntPtr display, IntPtr window, IntPtr property)
		{
			if (XGetWindowProperty(display, window, property, IntPtr.Zero, (IntPtr)1, false, (IntPtr)6, out var type, out var format, out var items, out _, out var data) != 0) return -1;
			try
			{
				return type != IntPtr.Zero && format == 32 && items != IntPtr.Zero ? Marshal.ReadIntPtr(data).ToInt64() : -1;
			}
			finally
			{
				if (data != IntPtr.Zero) XFree(data);
			}
		}

		private static bool Has(IntPtr display, IntPtr window, IntPtr property)
		{
			// AnyPropertyType is 0.
			if (XGetWindowProperty(display, window, property, IntPtr.Zero, (IntPtr)1, false, IntPtr.Zero, out var type, out _, out _, out _, out var data) != 0) return false;
			if (data != IntPtr.Zero) XFree(data);
			return type != IntPtr.Zero;
		}
	}
}
