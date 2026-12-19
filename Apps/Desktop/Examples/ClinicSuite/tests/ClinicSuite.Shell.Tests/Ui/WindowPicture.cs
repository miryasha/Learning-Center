using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ClinicSuite.Shell.Tests.Ui;

/// <summary>
/// Saves a picture of one window, and only that window. A plain screen capture would also copy whatever is behind
/// the window's invisible border (someone's email, another app): PrintWindow asks the window to draw itself instead.
/// </summary>
internal static partial class WindowPicture
{
    private const uint RenderFullContent = 2;          // PW_RENDERFULLCONTENT: needed for WPF (DirectX) content
    private const int ExtendedFrameBounds = 9;         // DWMWA_EXTENDED_FRAME_BOUNDS: the visible part of the window

    public static void Save(IntPtr window, string path)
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

        // Cut off the invisible resize border around the visible frame.
        var crop = new Rectangle(visible.Left - outer.Left, visible.Top - outer.Top,
                                 visible.Right - visible.Left, visible.Bottom - visible.Top);
        using var picture = whole.Clone(crop, whole.PixelFormat);
        picture.Save(path, ImageFormat.Png);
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
