using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BusyGarden.Motion;
using BusyGarden.Wpf;

namespace LockBlock;

/// <summary>--shot: every window in both languages and themes, and app.ico of the program itself. Nothing of the user is in them.</summary>
internal static class Pictures
{
    private const int Outside = -20000;

    /// <param name="then">The tests go on with the same windows: a process can have only one Application.</param>
    internal static int Make(string folder, Func<App, MainWindow, Task>? then = null)
    {
        AppFolder.Usual = AppFolder.Path = Path.Combine(Path.GetTempPath(), "busy-physalis-pictures");
        Directory.CreateDirectory(folder);
        var app = new App(new Diary(Services.About(), "demo"), demo: true) { Still = true };
        var code = 0;
        app.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                var window = await All(app, folder);
                if (then != null) await then(app, window);
            }
            catch (Exception error) { Console.Error.WriteLine(error); code = 1; }
            app.Dispatcher.InvokeShutdown();
        });
        Dispatcher.Run();
        return code;
    }

    private static async Task<MainWindow> All(App app, string folder)
    {
        var agrees = true;
        app.Pretend(() => agrees);
        Animations.User = false;
        WriteIcon(Path.Combine(folder, "app.ico"), app.Theme);
        File.WriteAllBytes(Path.Combine(folder, "flower.png"), Draw(app.Theme, 400));
        var window = app.Aside(Outside); // One for all: another language and theme come into the open window.
        await Everywhere(async () =>
        {
            app.Protection.Set(true);
            await Sections("section");
            await Small("on");
            window.Section = 0;
            app.Protection.Set(false);
            await Shoot(window, "off");
            await Small("off");
            agrees = false;
            app.Protection.Set(true);
            agrees = true;
            await Shoot(window, "failed");
            window.Section = 1;
            window.AskReset(true);
            await Shoot(window, "reset");
            window.AskReset(false);
        });
        app.Protection.Set(true);
        app.Services.Checker.UseDemoRelease();
        app.Services.Find();
        await Everywhere(async () =>
        {
            foreach (var hung in new[] { false, true }) await Helped(hung);
        });
        Install(folder, app.Theme);
        (window.Width, window.Height) = (window.MinWidth, window.MinHeight);
        await Everywhere(() => Sections("narrow")); // Also with a new version.
        (window.Width, window.Height) = (1400, 900);
        await Everywhere(() => Sections("wide"));
        return window;

        string Name() => (Speech.Russian ? "" : "english-") + (app.Theme.Dark ? "dark" : "light");

        async Task Everywhere(Func<Task> shoot)
        {
            foreach (var language in new[] { LanguageChoice.Russian, LanguageChoice.English })
                foreach (var choice in new[] { ThemeChoice.Light, ThemeChoice.Dark })
                {
                    app.Theme.Choose(choice);
                    Speech.Choose(language); // The last: the choices are drawn again after it.
                    await shoot();
                }
        }

        async Task Helped(bool hung)
        {
            var rescue = Rescue.Make(app.Services, hung, () => { });
            (rescue.WindowStartupLocation, rescue.Left, rescue.Top) = (WindowStartupLocation.Manual, Outside, 0);
            (rescue.ShowActivated, rescue.ShowInTaskbar, rescue.AppearOnShow) = (false, false, false);
            rescue.Show();
            await Shoot(rescue, hung ? "hung" : "crash");
            rescue.Close();
        }

        async Task Sections(string what)
        {
            foreach (var section in Enumerable.Range(0, window.Count))
            {
                window.Section = section;
                await Shoot(window, $"{what}-{section}");
            }
        }

        async Task Small(string state)
        {
            var menu = app.Menu!;
            (menu.Left, menu.Top) = (Outside, 0);
            menu.Show();
            app.Hint!.Say(Phrases.State(app.Protection.State), Phrases.Hint(app.Protection.State), new System.Drawing.Rectangle(Outside, 0, 24, 24));
            await Shoot(menu, $"menu-{state}");
            await Shoot(app.Hint, $"hint-{state}");
            menu.Hide();
            app.Hint.Leave();
        }

        async Task Shoot(Window shown, string what)
        {
            await Settle();
            Save((Visual)VisualTreeHelper.GetChild(shown, 0), new Size(shown.ActualWidth, shown.ActualHeight), Path.Combine(folder, $"{what}-{Name()}.png"));
        }
    }

    /// <summary>The movie of an installation: 0, 25, 50, 75 and 100 %, then two moments of waiting.</summary>
    private static void Install(string folder, Theme theme)
    {
        const int side = 144, gap = 12;
        foreach (var choice in new[] { ThemeChoice.Light, ThemeChoice.Dark })
        {
            theme.Choose(choice);
            var movie = Unfolding.Movie();
            Action<DrawingContext, Rect>[] frames = [.. new[] { 0, .25, .5, .75, 1 }.Select(share => new Action<DrawingContext, Rect>((canvas, box) => movie.Draw(canvas, box, share))),
                .. new[] { .3, .75 }.Select(moment => new Action<DrawingContext, Rect>((canvas, box) => movie.Ready!(canvas, box, moment)))];
            var visual = new DrawingVisual();
            var size = new Size(gap + frames.Length * (side + gap), side + 2 * gap);
            using (var canvas = visual.RenderOpen())
            {
                canvas.DrawRectangle((Brush)Application.Current.Resources["Raised"], null, new Rect(size));
                for (var i = 0; i < frames.Length; i++) frames[i](canvas, new Rect(gap + i * (side + gap), gap, side, side));
            }
            Save(visual, size, Path.Combine(folder, $"install-{(theme.Dark ? "dark" : "light")}.png"));
        }
    }

    internal static async Task Settle()
    {
        await Task.Delay(100);
        await Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
    }

    private static void Save(Visual visual, Size size, string file)
    {
        const int scale = 2;
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width * scale), (int)Math.Ceiling(size.Height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        File.WriteAllBytes(file, Png(bitmap));
    }

    private static byte[] Png(BitmapSource bitmap)
    {
        using var memory = new MemoryStream();
        new PngBitmapEncoder { Frames = { BitmapFrame.Create(bitmap) } }.Save(memory);
        return memory.ToArray();
    }

    /// <summary>Bright colors: they are seen on a light and on a dark taskbar or page.</summary>
    private static byte[] Draw(Theme theme, int size)
    {
        var flower = theme.Flower;
        var colors = new LanternPainter.Colors(Theme.Color(theme.Pair.Icon.First), Theme.Color(theme.Pair.Icon.Second), Theme.Color(flower.HeroColor!.Icon), Colors.White, flower.Lantern!);
        var visual = new DrawingVisual();
        var box = new Rect(0, 0, size, size);
        if (size >= 30) box.Inflate(size * .07, size * .07); // A large sign keeps a place for the fallen berry, here it is not needed.
        using (var canvas = visual.RenderOpen()) new LanternPainter().Sign(canvas, box, Lantern.Of(flower)!, new(LanternPose.Lit), colors);
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return Png(bitmap);
    }

    private static void WriteIcon(string file, Theme theme)
    {
        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 256];
        var pictures = sizes.Select(size => Draw(theme, size)).ToArray();
        using var writer = new BinaryWriter(File.Create(file));
        writer.Write((short)0); writer.Write((short)1); writer.Write((short)sizes.Length);
        var offset = 6 + 16 * sizes.Length;
        for (var i = 0; i < sizes.Length; i++)
        {
            writer.Write((byte)sizes[i]); writer.Write((byte)sizes[i]); writer.Write((short)0); // 256 is written as 0.
            writer.Write((short)1); writer.Write((short)32); writer.Write(pictures[i].Length); writer.Write(offset);
            offset += pictures[i].Length;
        }
        foreach (var picture in pictures) writer.Write(picture);
    }
}
