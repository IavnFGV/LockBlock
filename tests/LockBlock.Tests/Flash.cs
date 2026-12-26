using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using BusyGarden.Wpf;
using Xunit;

namespace LockBlock.Tests;

/// <summary>
/// Films the screen while a dark window opens: not one frame may be white. An eye misses such a flash.
/// Only on GitHub: the windows are really on the screen here.
/// </summary>
internal static class Flash
{
    private const int Wide = 1000, High = 740;

    internal static async Task Watch(App app, MainWindow window)
    {
        app.Theme.Choose(ThemeChoice.Dark);
        // Something calm behind, so that every bright point is ours.
        var back = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Background = Brushes.SteelBlue, Left = 0, Top = 0, Width = Wide, Height = High, ShowActivated = false, Topmost = true };
        back.Show();
        await Pictures.Settle();
        Assert.True(White() < .02, $"Something else is on the screen, {White():P1} of it is white");

        var rescue = Rescue.Make(app.Services, hung: false, () => { });
        Put(rescue);
        await Film("the first window of help", rescue.Show);
        rescue.Close();

        window.Hide();
        Put(window);
        (window.Width, window.Height) = (792, 592);
        await Film("the main window", window.Show);
        window.Hide();
        Animations.User = true;
        await Film("the main window from the clock", () => window.OpenFrom(new Rect(900, 680, 24, 24)));
        Animations.User = false;
        (window.Left, window.Topmost) = (-20000, false);
        back.Close();
        app.Theme.Choose(ThemeChoice.System);
        await Pictures.Settle();

        static void Put(Window one) => (one.WindowStartupLocation, one.Left, one.Top, one.Topmost) = (WindowStartupLocation.Manual, 60, 40, true);
    }

    private static async Task Film(string what, Action open)
    {
        using var stop = new CancellationTokenSource();
        var film = Task.Run(() =>
        {
            var frames = new List<double>();
            while (!stop.IsCancellationRequested) frames.Add(White());
            return frames;
        });
        await Task.Delay(100);
        open();
        await Task.Delay(1500);
        stop.Cancel();
        var frames = await film;
        Console.WriteLine($"{what}: {frames.Count} frames, white at most {frames.Max():P1}, at the end {frames[^1]:P1}");
        Assert.True(frames.Count > 10, $"{what}: only {frames.Count} frames");
        Assert.NotEqual(frames[0], frames[^1]); // The window has come.
        Assert.True(frames.Max() < frames[^1] + .03, $"{what}: a white flash, {frames.Max():P1} of the screen");
    }

    /// <summary>The share of nearly white points of the screen.</summary>
    private static double White()
    {
        var screen = GetDC(0);
        var memory = CreateCompatibleDC(screen);
        var bitmap = CreateCompatibleBitmap(screen, Wide, High);
        var old = SelectObject(memory, bitmap);
        BitBlt(memory, 0, 0, Wide, High, screen, 0, 0, 0x40CC0020); // SRCCOPY with the transparent windows.
        SelectObject(memory, old);
        var header = new Header { Size = 40, Width = Wide, Height = -High, Planes = 1, Bits = 32 };
        var points = new uint[Wide * High];
        GetDIBits(memory, bitmap, 0, High, points, ref header, 0);
        DeleteObject(bitmap);
        DeleteDC(memory);
        ReleaseDC(0, screen);
        return points.Count(point => (point & 0xFF) > 235 && (point >> 8 & 0xFF) > 235 && (point >> 16 & 0xFF) > 235) / (double)points.Length;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Header { public int Size, Width, Height; public short Planes, Bits; public int Compression, Image, X, Y, Used, Important; }

    [DllImport("user32.dll")] private static extern nint GetDC(nint window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint canvas);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint canvas);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleBitmap(nint canvas, int width, int height);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint canvas, nint thing);
    [DllImport("gdi32.dll")] private static extern bool BitBlt(nint to, int x, int y, int width, int height, nint from, int left, int top, uint how);
    [DllImport("gdi32.dll")] private static extern int GetDIBits(nint canvas, nint bitmap, uint first, uint count, [Out] uint[] points, ref Header header, uint usage);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint thing);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint canvas);
}
