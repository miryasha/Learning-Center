using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TimeLog.Tests.UiTests;

/// <summary>
/// Takes a picture of one window, and only that window. A plain screen capture would also copy whatever is in front of
/// or behind it (someone's email, another app): PrintWindow asks the window to draw itself instead, so the picture is
/// right even while other windows cover it.
/// </summary>
internal static partial class WindowPicture
{
    private const uint RenderFullContent = 2;          // PW_RENDERFULLCONTENT: needed for WPF (DirectX) content
    private const int ExtendedFrameBounds = 9;         // DWMWA_EXTENDED_FRAME_BOUNDS: the visible part of the window

    public static void Save(IntPtr window, string path)
    {
        using var picture = Capture(window);
        picture.Save(path, ImageFormat.Png);
    }

    /// <summary>The window as a bitmap, without the invisible resize border. The caller disposes it.</summary>
    public static Bitmap Capture(IntPtr window)
    {
        GetWindowRect(window, out var outer);
        if (DwmGetWindowAttribute(window, ExtendedFrameBounds, out var visible, Marshal.SizeOf<Rect>()) != 0)
            visible = outer;

        using var whole = new Bitmap(outer.Right - outer.Left, outer.Bottom - outer.Top);
        using (var g = Graphics.FromImage(whole))
        {
            var hdc = g.GetHdc();
            PrintWindow(window, hdc, RenderFullContent);
            g.ReleaseHdc(hdc);
        }

        var crop = new Rectangle(visible.Left - outer.Left, visible.Top - outer.Top,
                                 visible.Right - visible.Left, visible.Bottom - visible.Top);
        return whole.Clone(crop, whole.PixelFormat);
    }

    /// <summary>
    /// For a failed test: what the screen really shows at one point of the window, <paramref name="fromLeft"/> pixels from
    /// its left edge and <paramref name="fromBottom"/> up from its bottom. Read only when this window is the one on top
    /// at that point, so nothing of another app is ever read. Tells "the window drew nothing" from "the picture failed".
    /// </summary>
    public static string DescribeOnScreen(IntPtr window, int fromLeft, int fromBottom)
    {
        if (DwmGetWindowAttribute(window, ExtendedFrameBounds, out var visible, Marshal.SizeOf<Rect>()) != 0)
            GetWindowRect(window, out visible);

        var point = new Point(visible.Left + fromLeft, visible.Bottom - fromBottom);
        var onTop = GetAncestor(WindowFromPoint(new NativePoint { X = point.X, Y = point.Y }), RootWindow);
        if (onTop != window)
            return $"covered by a window of {OwnerOf(onTop, window)}";

        using var pixel = new Bitmap(1, 1);
        using (var g = Graphics.FromImage(pixel))
            g.CopyFromScreen(point, Point.Empty, new Size(1, 1));
        return $"brightness {pixel.GetPixel(0, 0).GetBrightness():0.00}";
    }

    /// <summary>
    /// Which program a covering window belongs to: the program's name only, never the window's title (a title can hold
    /// personal data, such as a file or an email subject).
    /// </summary>
    private static string OwnerOf(IntPtr other, IntPtr ours)
    {
        _ = GetWindowThreadProcessId(other, out var otherId);
        _ = GetWindowThreadProcessId(ours, out var ourId);
        if (otherId == ourId)
            return "this same app (another of its own windows)";
        try
        {
            using var process = Process.GetProcessById((int)otherId);
            return $"the program \"{process.ProcessName}\"";
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            return "a program that has closed since";
        }
    }

    private const uint RootWindow = 2;                 // GA_ROOT: the top-level window that owns a child window

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [LibraryImport("user32.dll")]
    private static partial IntPtr WindowFromPoint(NativePoint point);

    [LibraryImport("user32.dll")]
    private static partial IntPtr GetAncestor(IntPtr window, uint flags);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(IntPtr window, out Rect rect);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PrintWindow(IntPtr window, IntPtr hdc, uint flags);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmGetWindowAttribute(IntPtr window, int attribute, out Rect value, int size);
}
